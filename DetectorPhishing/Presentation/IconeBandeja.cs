using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using DetectorPhishing.Application;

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
    private readonly CancellationTokenSource _cancelamentoAutorizacao = new();
    private StatusMonitoramento _statusAtual = StatusMonitoramento.SemAutorizacao;
    private bool _operacaoDeContaEmAndamento;
    private bool _disposed;

    public IconeBandeja(IAutorizadorOAuth2 autorizador)
    {
        _autorizador = autorizador ?? throw new ArgumentNullException(nameof(autorizador));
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

        _notificador = new NotificadorBandeja(_icone);
    }

    public INotificador Notificador => _notificador;

    public void AtualizarStatus(StatusMonitoramento status)
    {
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
        _icone.Visible = false;
        _icone.Dispose();
        _menu.Dispose();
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
            AtualizarStatus(autorizado ? StatusMonitoramento.Autorizado : StatusMonitoramento.SemAutorizacao);
            if (autorizado)
                MostrarAviso("Conta autorizada com OAuth2.");
            else
                MostrarErroAutorizacao("O Google não retornou um token de acesso. Nenhuma permissão foi concedida; tente autorizar novamente.");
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
            await _autorizador.DesautorizarAsync(_cancelamentoAutorizacao.Token);
            AtualizarStatus(StatusMonitoramento.SemAutorizacao);
            MostrarAviso("Sessão encerrada. Autorize uma conta novamente para acessar o Gmail.");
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
