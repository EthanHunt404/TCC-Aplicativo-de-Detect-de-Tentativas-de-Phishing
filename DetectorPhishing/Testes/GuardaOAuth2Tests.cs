using DetectorPhishing.Infrastructure;
using Xunit;

namespace DetectorPhishing.Testes;

public static class GuardaOAuth2Tests
{
    [Fact]
    public static async Task AutorizacaoSemConfiguracaoLocalNaoAbreNavegador()
    {
        var diretorioTemporario = Path.Combine(Path.GetTempPath(), $"PhishingDetector-{Guid.NewGuid():N}");
        var caminhoConfiguracao = Path.Combine(diretorioTemporario, "oauth.local.json");
        var diretorioTokens = Path.Combine(diretorioTemporario, "tokens");
        var guarda = new GuardaOAuth2(caminhoConfiguracao, diretorioTokens);

        var autorizado = await guarda.AutorizarAsync(CancellationToken.None);

        Assert.False(autorizado);
        Assert.False(Directory.Exists(diretorioTokens));
    }
}
