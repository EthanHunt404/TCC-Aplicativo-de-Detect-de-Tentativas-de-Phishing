using DetectorPhishing.Infrastructure;
using Xunit;

namespace DetectorPhishing.Testes;

public static class GuardaOAuth2Tests
{
    [Fact]
    public static async Task AutorizacaoSemConfiguracaoLocalNaoAbreNavegador()
    {
        var caminhoConfiguracao = Path.Combine(
            Path.GetTempPath(),
            $"PhishingDetector-{Guid.NewGuid():N}",
            "oauth.local.json");
        var guarda = new GuardaOAuth2(caminhoConfiguracao);

        var autorizado = await guarda.AutorizarAsync(CancellationToken.None);

        Assert.False(autorizado);
    }
}
