using DetectorPhishing.Infrastructure;
using DetectorPhishing.Application;
using DetectorPhishing.Presentation;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Util.Store;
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

    [Fact]
    public static void FalhaDeAutorizacaoPermiteNovaTentativa()
    {
        Assert.True(IconeBandeja.PodeAutorizar(StatusMonitoramento.SemAutorizacao, operacaoEmAndamento: false));
        Assert.False(IconeBandeja.PodeAutorizar(StatusMonitoramento.SemAutorizacao, operacaoEmAndamento: true));
        Assert.False(IconeBandeja.PodeAutorizar(StatusMonitoramento.Autorizado, operacaoEmAndamento: false));
    }

    [Fact]
    public static async Task SairDaContaRemoveSomenteOTokenGmailAtivo()
    {
        var diretorioTemporario = Path.Combine(Path.GetTempPath(), $"PhishingDetector-{Guid.NewGuid():N}");
        var diretorioTokens = Path.Combine(diretorioTemporario, "tokens");
        var armazenamento = new FileDataStore(diretorioTokens, fullPath: true);
        var guarda = new GuardaOAuth2(
            Path.Combine(diretorioTemporario, "oauth.local.json"),
            diretorioTokens);

        try
        {
            Assert.False(await guarda.TemAutorizacaoLocalAsync());
            await armazenamento.StoreAsync("gmail-account", new TokenResponse { AccessToken = "fake-access-token" });
            await armazenamento.StoreAsync("unrelated-account", new TokenResponse { AccessToken = "other-fake-token" });

            Assert.True(await guarda.TemAutorizacaoLocalAsync());
            Assert.True(IconeBandeja.PodeSairDaConta(StatusMonitoramento.Autorizado, operacaoEmAndamento: false));
            Assert.False(IconeBandeja.PodeSairDaConta(StatusMonitoramento.Autorizado, operacaoEmAndamento: true));
            await guarda.DesautorizarAsync(CancellationToken.None);

            Assert.False(await guarda.TemAutorizacaoLocalAsync());
            Assert.Null(await armazenamento.GetAsync<TokenResponse>("gmail-account"));
            Assert.Equal("other-fake-token", (await armazenamento.GetAsync<TokenResponse>("unrelated-account"))?.AccessToken);
            Assert.True(IconeBandeja.PodeAutorizar(StatusMonitoramento.SemAutorizacao, operacaoEmAndamento: false));
            Assert.False(IconeBandeja.PodeSairDaConta(StatusMonitoramento.SemAutorizacao, operacaoEmAndamento: false));
        }
        finally
        {
            if (Directory.Exists(diretorioTemporario))
                Directory.Delete(diretorioTemporario, recursive: true);
        }
    }
}
