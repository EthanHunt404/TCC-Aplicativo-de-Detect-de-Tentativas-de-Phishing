using System.Threading.Channels;
using DetectorPhishing.Domain;

namespace DetectorPhishing.Application;

public interface ICapturadorEmail
{
    Task IniciarAsync(
        CredencialEmailOAuth credencial,
        Func<CancellationToken, Task<CredencialEmailOAuth?>> obterCredencialAtualizada,
        ChannelWriter<ConteudoRelevante> mensagens,
        Action<StatusMonitoramento> atualizarStatus,
        CancellationToken cancellationToken);

    Task PararAsync(CancellationToken cancellationToken);
}
