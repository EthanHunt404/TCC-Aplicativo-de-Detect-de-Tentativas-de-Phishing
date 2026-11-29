using System.Diagnostics;
using System.Drawing;
using System.Threading.Channels;
using System.Windows.Forms;
using DetectorPhishing.Application;
using DetectorPhishing.Domain;

namespace DetectorPhishing.Presentation;

public sealed class IconeBandeja : IDisposable
{
    private readonly ContextMenuStrip _menu;
    private readonly NotifyIcon _icone;
    private readonly ToolStripMenuItem _itemStatus;
    private readonly ToolStripMenuItem _itemAutorizar;
    private readonly ToolStripMenuItem _itemSairDaConta;
    private readonly NotificadorBandeja _notificador;
    private readonly IAutorizadorOAuth2 _autorizador;
    private readonly ICapturadorEmail _capturador;
    private readonly ChannelWriter<ConteudoRelevante> _mensagens;
    private readonly Control _despachante;
    private readonly Form _janelaOculta;
    private readonly CancellationTokenSource _cancelamentoAutorizacao = new();
    private StatusMonitoramento _statusAtual = StatusMonitoramento.SemAutorizacao;
    private bool _operacaoDeContaEmAndamento;
    private bool _disposed;

    public IconeBandeja(
        IAutorizadorOAuth2 autorizador,
        ICapturadorEmail capturador,
        ChannelWriter<ConteudoRelevante> mensagens)
    {
        _autorizador = autorizador ?? throw new ArgumentNullException(nameof(autorizador));
        _capturador = capturador ?? throw new ArgumentNullException(nameof(capturador));
        _mensagens = mensagens ?? throw new ArgumentNullException(nameof(mensagens));
        _despachante = new Control();
        _ = _despachante.Handle;
        _janelaOculta = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Size = new Size(1, 1),
            Opacity = 0
        };
        _ = _janelaOculta.Handle;
        _itemStatus = new ToolStripMenuItem("Status: Sem autorização")
        {
            Enabled = false
        };

        _itemAutorizar = new ToolStripMenuItem("Autorizar conta de e-mail");
        _itemAutorizar.Click += AoAutorizarContaClicado;
        _itemSairDaConta = new ToolStripMenuItem("Sair da conta")
        {
            Enabled = false
        };
        _itemSairDaConta.Click += AoSairDaContaClicado;

        var itemAbrirRelatorios = new ToolStripMenuItem("Abrir pasta de relatórios");
        itemAbrirRelatorios.Click += (_, _) => AbrirPastaRelatorios();

        var itemSair = new ToolStripMenuItem("Sair");
        itemSair.Click += (_, _) => System.Windows.Forms.Application.ExitThread();

        _menu = new ContextMenuStrip();
        _menu.Items.AddRange(new ToolStripItem[]
        {
            _itemStatus,
            _itemAutorizar,
            _itemSairDaConta,
            itemAbrirRelatorios,
            itemSair
        });

        _icone = new NotifyIcon
        {
            ContextMenuStrip = _menu,
            Icon = SystemIcons.Shield,
            Text = "Phishing Detector - Sem autorização",
            Visible = true
        };
        _icone.MouseClick += AoClicarNoIcone;

        _notificador = new NotificadorBandeja(_icone);
    }

    public INotificador Notificador => _notificador;

    public Form JanelaOculta => _janelaOculta;

    public async Task IniciarMonitoramentoAsync(CancellationToken cancellationToken)
    {
        var credencial = await _autorizador.ObterCredencialAsync(cancellationToken)
            ?? throw new InvalidOperationException("Não há uma credencial OAuth válida para monitorar o Gmail.");

        await _capturador.IniciarAsync(
            credencial,
            token => _autorizador.ObterCredencialAsync(token),
            _mensagens,
            AtualizarStatus,
            cancellationToken);
    }

    public void ReportarFalhaMonitoramento(string mensagem)
    {
        if (_disposed)
            return;

        if (_despachante.InvokeRequired)
        {
            if (!_despachante.IsDisposed && _despachante.IsHandleCreated)
                _despachante.BeginInvoke((Action)(() => ReportarFalhaMonitoramento(mensagem)));
            return;
        }

        MostrarErroAutorizacao(mensagem);
    }

    public void AtualizarStatus(StatusMonitoramento status)
    {
        if (_disposed)
            return;

        if (_despachante.InvokeRequired)
        {
            if (!_despachante.IsDisposed && _despachante.IsHandleCreated)
                _despachante.BeginInvoke((Action)(() => AtualizarStatus(status)));
            return;
        }

        var textoStatus = status switch
        {
            StatusMonitoramento.SemAutorizacao => "Sem autorização",
            StatusMonitoramento.Autorizando => "Autorizando",
            StatusMonitoramento.Autorizado => "Autorizado",
            StatusMonitoramento.Conectando => "Conectando",
            StatusMonitoramento.Monitorando => "Monitorando",
            StatusMonitoramento.Reconectando => "Reconectando",
            StatusMonitoramento.BaseIndisponivel => "Base indisponível",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Status de monitoramento inválido.")
        };

        _statusAtual = status;
        _itemStatus.Text = $"Status: {textoStatus}";
        _icone.Text = $"Phishing Detector - {textoStatus}";
        AtualizarEstadoAcoesConta();
    }

    public void Dispose()
    {
        _disposed = true;
        _cancelamentoAutorizacao.Cancel();
        _cancelamentoAutorizacao.Dispose();
        _notificador.Dispose();
        _icone.MouseClick -= AoClicarNoIcone;
        _icone.Visible = false;
        _icone.Dispose();
        _menu.Dispose();
        _janelaOculta.Close();
        _janelaOculta.Dispose();
        _despachante.Dispose();
    }

    private async void AoAutorizarContaClicado(object? sender, EventArgs e)
    {
        if (!PodeAutorizar(_statusAtual, _operacaoDeContaEmAndamento))
            return;

        _operacaoDeContaEmAndamento = true;
        AtualizarStatus(StatusMonitoramento.Autorizando);

        try
        {
            var autorizado = await _autorizador.AutorizarAsync(_cancelamentoAutorizacao.Token);
            if (!autorizado)
            {
                AtualizarStatus(StatusMonitoramento.SemAutorizacao);
                MostrarErroAutorizacao("O Google não retornou um token de acesso. Nenhuma permissão foi concedida; tente autorizar novamente.");
                return;
            }

            AtualizarStatus(StatusMonitoramento.Autorizado);
            try
            {
                await IniciarMonitoramentoAsync(_cancelamentoAutorizacao.Token);
                MostrarAviso("Conta autorizada. Conectando à Inbox do Gmail para monitorar novas mensagens.");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                AtualizarStatus(StatusMonitoramento.BaseIndisponivel);
                MostrarErroAutorizacao($"A conta foi autorizada, mas o monitoramento do Gmail não iniciou ({ex.GetType().Name}): {ex.Message} Saia da conta e tente autorizar novamente se o Google exigir novas permissões.");
            }
        }
        catch (OperationCanceledException) when (_disposed)
        {
        }
        catch (OperationCanceledException)
        {
            AtualizarStatus(StatusMonitoramento.SemAutorizacao);
            MostrarAviso("Autorização cancelada.");
        }
        catch (AutorizacaoOAuth2Exception ex)
        {
            AtualizarStatus(StatusMonitoramento.SemAutorizacao);
            MostrarErroAutorizacao(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            AtualizarStatus(StatusMonitoramento.SemAutorizacao);
            MostrarErroAutorizacao($"{ex.GetType().Name}: {ex.Message}");
        }
        catch (Exception ex)
        {
            AtualizarStatus(StatusMonitoramento.SemAutorizacao);
            MostrarErroAutorizacao($"Falha inesperada ({ex.GetType().Name}): {ex.Message}");
        }
        finally
        {
            if (!_disposed)
            {
                _operacaoDeContaEmAndamento = false;
                AtualizarEstadoAcoesConta();
            }
        }
    }

    private async void AoSairDaContaClicado(object? sender, EventArgs e)
    {
        if (!PodeSairDaConta(_statusAtual, _operacaoDeContaEmAndamento))
            return;

        _operacaoDeContaEmAndamento = true;
        AtualizarEstadoAcoesConta();

        try
        {
            await _capturador.PararAsync(_cancelamentoAutorizacao.Token);
            await _autorizador.DesautorizarAsync(_cancelamentoAutorizacao.Token);
            AtualizarStatus(StatusMonitoramento.SemAutorizacao);
            MostrarAviso("Monitoramento parado e sessão encerrada. Autorize uma conta novamente para acessar o Gmail.");
        }
        catch (OperationCanceledException) when (_disposed)
        {
        }
        catch (OperationCanceledException)
        {
            MostrarAviso("Saída da conta cancelada.");
        }
        catch (Exception ex)
        {
            MostrarErroAutorizacao($"Falha ao sair da conta ({ex.GetType().Name}): {ex.Message}");
        }
        finally
        {
            if (!_disposed)
            {
                _operacaoDeContaEmAndamento = false;
                AtualizarEstadoAcoesConta();
            }
        }
    }

    internal static bool PodeAutorizar(StatusMonitoramento status, bool operacaoEmAndamento)
    {
        return !operacaoEmAndamento && status == StatusMonitoramento.SemAutorizacao;
    }

    internal static bool PodeSairDaConta(StatusMonitoramento status, bool operacaoEmAndamento)
    {
        return !operacaoEmAndamento
            && status is StatusMonitoramento.Autorizado
                or StatusMonitoramento.Conectando
                or StatusMonitoramento.Monitorando
                or StatusMonitoramento.Reconectando
                or StatusMonitoramento.BaseIndisponivel;
    }

    private void AtualizarEstadoAcoesConta()
    {
        _itemAutorizar.Enabled = PodeAutorizar(_statusAtual, _operacaoDeContaEmAndamento);
        _itemSairDaConta.Enabled = PodeSairDaConta(_statusAtual, _operacaoDeContaEmAndamento);
    }

    private void AoClicarNoIcone(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;

        var pontoTela = Cursor.Position;
        var pontoJanela = _janelaOculta.PointToClient(pontoTela);
        _menu.Show(_janelaOculta, pontoJanela);
    }

    private void AbrirPastaRelatorios()
    {
        var documentos = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (string.IsNullOrWhiteSpace(documentos))
            throw new InvalidOperationException("A pasta de documentos do usuário não está disponível.");

        var pastaRelatorios = Path.Combine(documentos, "Phishing Reports");
        if (!Directory.Exists(pastaRelatorios))
        {
            MostrarAviso("Nenhum relatório gerado ainda");
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = pastaRelatorios,
            UseShellExecute = true
        });
    }

    private void MostrarAviso(string mensagem)
    {
        _notificador.NotificarInformacao(mensagem);
    }

    private static void MostrarErroAutorizacao(string mensagem)
    {
        MessageBox.Show(
            mensagem,
            "Falha na autorização Google",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
