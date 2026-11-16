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

    [Fact]
    public static void ConfiguracaoOAuthAceitaSelecaoDeContaSemEmailPredefinido()
    {
        var diretorioTemporario = Path.Combine(Path.GetTempPath(), $"PhishingDetector-{Guid.NewGuid():N}");
        Directory.CreateDirectory(diretorioTemporario);
        var caminhoConfiguracao = Path.Combine(diretorioTemporario, "oauth.local.json");

        try
        {
            File.WriteAllText(caminhoConfiguracao, "{\"client_id\":\"test-client-id\",\"client_secret\":\"test-client-secret\"}");

            var configuracao = ConfiguracaoOAuth.Carregar(caminhoConfiguracao);

            Assert.NotNull(configuracao);
            Assert.Equal("test-client-id", configuracao.ClientId);
            Assert.Equal("test-client-secret", configuracao.ClientSecret);
        }
        finally
        {
            Directory.Delete(diretorioTemporario, recursive: true);
        }
    }
}
