namespace DetectorPhishing.Application;

public interface IAutorizadorOAuth2
{
    Task<bool> AutorizarAsync(CancellationToken cancellationToken);
    Task<CredencialEmailOAuth?> ObterCredencialAsync(CancellationToken cancellationToken = default);
    Task DesautorizarAsync(CancellationToken cancellationToken);
}
