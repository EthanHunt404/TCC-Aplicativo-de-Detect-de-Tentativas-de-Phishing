using DetectorPhishing.Infrastructure;
using DetectorPhishing.Presentation;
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

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => guarda.AutorizarAsync(CancellationToken.None));

        Assert.Contains("OAuth Client", erro.Message);
        Assert.Contains("client_id", erro.Message);
        Assert.Contains("client_secret", erro.Message);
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

    [Fact]
    public static void DiagnosticoOAuthIncluiCausaERedigeCredenciais()
    {
        var configuracao = new ConfiguracaoOAuth
        {
            ClientId = "test-client-id",
            ClientSecret = "test-client-secret"
        };
        var excecao = new InvalidOperationException("Falha com test-client-id e test-client-secret.");

        var erro = GuardaOAuth2.CriarErro("Falha OAuth.", excecao, configuracao);

        Assert.Contains("InvalidOperationException", erro.Message);
        Assert.Contains("Falha com", erro.Message);
        Assert.DoesNotContain("test-client-id", erro.Message);
        Assert.DoesNotContain("test-client-secret", erro.Message);
    }

    [Fact]
    public static void CliqueEmNotificacaoSemRelatorioEhIgnorado()
    {
        var abriuRelatorio = NotificadorBandeja.AbrirRelatorioSeAssociado(null);

        Assert.False(abriuRelatorio);
    }
}
