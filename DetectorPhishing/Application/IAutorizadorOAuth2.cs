namespace DetectorPhishing.Application;

public interface IAutorizadorOAuth2
{
    Task<bool> AutorizarAsync(CancellationToken cancellationToken);
    Task DesautorizarAsync(CancellationToken cancellationToken);
}
