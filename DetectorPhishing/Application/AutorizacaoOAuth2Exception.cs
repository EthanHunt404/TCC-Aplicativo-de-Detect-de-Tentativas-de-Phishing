namespace DetectorPhishing.Application;

public sealed class AutorizacaoOAuth2Exception : Exception
{
    public AutorizacaoOAuth2Exception(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
