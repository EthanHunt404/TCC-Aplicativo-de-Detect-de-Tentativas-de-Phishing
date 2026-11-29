using System.Threading.Channels;
using DetectorPhishing.Application;
using DetectorPhishing.Domain;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using MimeKit;

namespace DetectorPhishing.Infrastructure;

public sealed class CapturadorImap : ICapturadorEmail
{
    private static readonly TimeSpan IntervaloConsulta = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan IntervaloReconexao = TimeSpan.FromSeconds(15);
    private readonly object _sincronizacao = new();
    private readonly MedidorDeLatencia? _medidor;
    private CancellationTokenSource? _cancelamento;
    private Task? _tarefaMonitoramento;

    public CapturadorImap(MedidorDeLatencia? medidor = null)
    {
        _medidor = medidor;
    }

    public Task IniciarAsync(
        CredencialEmailOAuth credencial,
        Func<CancellationToken, Task<CredencialEmailOAuth?>> obterCredencialAtualizada,
        ChannelWriter<ConteudoRelevante> mensagens,
        Action<StatusMonitoramento> atualizarStatus,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(credencial);
        ArgumentNullException.ThrowIfNull(obterCredencialAtualizada);
        ArgumentNullException.ThrowIfNull(mensagens);
        ArgumentNullException.ThrowIfNull(atualizarStatus);

        lock (_sincronizacao)
        {
            if (_tarefaMonitoramento is { IsCompleted: false })
                throw new InvalidOperationException("Já existe um monitoramento de e-mail ativo.");

            _cancelamento?.Dispose();
            _cancelamento = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var token = _cancelamento.Token;
            _tarefaMonitoramento = Task.Run(
                () => MonitorarAsync(credencial, obterCredencialAtualizada, mensagens, atualizarStatus, token),
                CancellationToken.None);
        }

        atualizarStatus(StatusMonitoramento.Conectando);
        return Task.CompletedTask;
    }

    public async Task PararAsync(CancellationToken cancellationToken)
    {
        Task? tarefa;
        CancellationTokenSource? cancelamento;

        lock (_sincronizacao)
        {
            tarefa = _tarefaMonitoramento;
            cancelamento = _cancelamento;
            cancelamento?.Cancel();
        }

        if (tarefa != null)
            await tarefa.WaitAsync(cancellationToken);

        lock (_sincronizacao)
        {
            if (ReferenceEquals(_tarefaMonitoramento, tarefa))
            {
                _tarefaMonitoramento = null;
                _cancelamento = null;
                cancelamento?.Dispose();
            }
        }
    }

    internal static uint DeterminarPrimeiroUid(uint uidNext)
    {
        if (uidNext == 0)
            throw new ArgumentOutOfRangeException(nameof(uidNext), "O servidor IMAP retornou UIDNEXT inválido.");

        return uidNext;
    }

    internal static bool PossuiMarcadorLixeira(IEnumerable<string>? marcadores)
    {
        return marcadores?.Any(marcador =>
            string.Equals(marcador.Trim().TrimStart('\\'), "Trash", StringComparison.OrdinalIgnoreCase)) == true;
    }

    internal static bool DeveCapturar(uint uid, uint primeiroUid, IEnumerable<string>? marcadores)
    {
        return uid >= primeiroUid && !PossuiMarcadorLixeira(marcadores);
    }

    internal static UidSearchQuery CriarConsultaUidsNovos(uint primeiroUid)
    {
        return SearchQuery.Uids(new UniqueIdRange(new UniqueId(primeiroUid), UniqueId.MaxValue));
    }

    private async Task MonitorarAsync(
        CredencialEmailOAuth credencialInicial,
        Func<CancellationToken, Task<CredencialEmailOAuth?>> obterCredencialAtualizada,
        ChannelWriter<ConteudoRelevante> mensagens,
        Action<StatusMonitoramento> atualizarStatus,
        CancellationToken cancellationToken)
    {
        uint? uidValidity = null;
        uint primeiroUid = 0;
        var conexaoEstabelecida = false;

        while (!cancellationToken.IsCancellationRequested)
        {
            using var cliente = new ImapClient();
            try
            {
                var credencial = conexaoEstabelecida
                    ? await obterCredencialAtualizada(cancellationToken)
                        ?? throw new InvalidOperationException("Não foi possível renovar a credencial da conta Gmail.")
                    : credencialInicial;

                await cliente.ConnectAsync(
                    "imap.gmail.com",
                    993,
                    SecureSocketOptions.SslOnConnect,
                    cancellationToken);
                await cliente.AuthenticateAsync(
                    new SaslMechanismOAuth2(credencial.EnderecoEmail, credencial.AccessToken),
                    cancellationToken);

                var inbox = cliente.Inbox;
                await inbox.OpenAsync(FolderAccess.ReadOnly, cancellationToken);

                if (uidValidity != inbox.UidValidity || primeiroUid == 0)
                {
                    uidValidity = inbox.UidValidity;
                    var uidNextInicial = inbox.UidNext
                        ?? throw new InvalidDataException("O servidor IMAP não informou UIDNEXT para a Inbox.");
                    primeiroUid = DeterminarPrimeiroUid(uidNextInicial.Id);
                }

                conexaoEstabelecida = true;
                RegistroAplicacao.RegistrarEvento(
                    primeiroUid.ToString(),
                    "monitoramento_imap",
                    0,
                    "iniciado");
                atualizarStatus(StatusMonitoramento.Monitorando);

                while (cliente.IsConnected && !cancellationToken.IsCancellationRequested)
                {
                    await inbox.CheckAsync(cancellationToken);
                    primeiroUid = await ProcessarMensagensNovasAsync(
                        inbox,
                        primeiroUid,
                        mensagens,
                        cancellationToken);
                    await Task.Delay(IntervaloConsulta, cancellationToken);
                }

                throw new IOException("A conexão IMAP foi encerrada pelo servidor.");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                atualizarStatus(conexaoEstabelecida
                    ? StatusMonitoramento.Reconectando
                    : StatusMonitoramento.BaseIndisponivel);
                RegistroAplicacao.RegistrarEvento(
                    "-",
                    "captura_imap",
                    0,
                    $"falha:{ex.GetType().Name}");

                await Task.Delay(IntervaloReconexao, cancellationToken);
            }
        }
    }

    private async Task<uint> ProcessarMensagensNovasAsync(
        IMailFolder inbox,
        uint primeiroUid,
        ChannelWriter<ConteudoRelevante> mensagens,
        CancellationToken cancellationToken)
    {
        var uids = await inbox.SearchAsync(
            CriarConsultaUidsNovos(primeiroUid),
            cancellationToken);
        if (uids.Count == 0)
            return primeiroUid;

        var resumos = await inbox.FetchAsync(
            uids,
            MessageSummaryItems.UniqueId | MessageSummaryItems.GMailLabels,
            cancellationToken);

        var conteudos = new List<(uint Uid, ConteudoRelevante Conteudo)>();
        var proximoUid = primeiroUid;
        foreach (var resumo in resumos.OrderBy(resumo => resumo.UniqueId.Id))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (resumo.UniqueId.Id < proximoUid)
                continue;

            proximoUid = resumo.UniqueId.Id == uint.MaxValue
                ? uint.MaxValue
                : resumo.UniqueId.Id + 1;

            var uid = resumo.UniqueId.Id.ToString();
            if (!DeveCapturar(resumo.UniqueId.Id, primeiroUid, resumo.GMailLabels))
            {
                RegistroAplicacao.RegistrarEvento(uid, "captura_imap", 0, "lixeira_ignorada");
                continue;
            }

            var instanteCaptura = _medidor?.IniciarCaptura();
            var mensagem = await inbox.GetMessageAsync(resumo.UniqueId, cancellationToken);
            try
            {
                var conteudo = ExtratorDeConteudo.Extrair(mensagem);
                if (conteudo == null)
                {
                    RegistroAplicacao.RegistrarEvento(uid, "extracao_email", 0, "sem_hyperlink");
                    continue;
                }

                if (instanteCaptura.HasValue)
                    _medidor!.RegistrarCaptura(conteudo, instanteCaptura.Value);
                conteudos.Add((resumo.UniqueId.Id, conteudo));
                RegistroAplicacao.RegistrarEvento(uid, "extracao_email", 0, "hyperlink_extraido");
            }
            catch (InvalidDataException ex)
            {
                RegistroAplicacao.RegistrarEvento(
                    uid,
                    "extracao_email",
                    0,
                    $"falha:{ex.GetType().Name}");
            }
        }

        foreach (var (uid, conteudo) in conteudos)
        {
            await mensagens.WriteAsync(conteudo, cancellationToken);
            RegistroAplicacao.RegistrarEvento(uid.ToString(), "captura_imap", 0, "enfileirada");
        }

        return proximoUid;
    }
}
