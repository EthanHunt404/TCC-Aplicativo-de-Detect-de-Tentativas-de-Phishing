using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text.Json;
using DetectorPhishing.Application;
using Google;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Util.Store;

namespace DetectorPhishing.Infrastructure;

public sealed class GuardaOAuth2 : IAutorizadorOAuth2
{
    private const string IdentificadorConta = "gmail-account";
    private const string UrlPerfilGoogle = "https://www.googleapis.com/oauth2/v2/userinfo";
    private static readonly string[] Escopos =
    {
        "https://mail.google.com/",
        "https://www.googleapis.com/auth/userinfo.email"
    };
    private static readonly HttpClient ClienteHttp = new();
    private readonly string? _caminhoConfiguracao;
    private readonly string? _diretorioTokens;

    public GuardaOAuth2(string? caminhoConfiguracao = null, string? diretorioTokens = null)
    {
        _caminhoConfiguracao = caminhoConfiguracao;
        _diretorioTokens = diretorioTokens;
    }

    public async Task<bool> AutorizarAsync(CancellationToken cancellationToken)
    {
        var token = await ObterTokenAsync(interativo: true, cancellationToken);
        return !string.IsNullOrWhiteSpace(token);
    }

    public async Task<CredencialEmailOAuth?> ObterCredencialAsync(CancellationToken cancellationToken = default)
    {
        var accessToken = await ObterTokenAsync(interativo: false, cancellationToken);
        if (string.IsNullOrWhiteSpace(accessToken))
            return null;

        using var requisicao = new HttpRequestMessage(HttpMethod.Get, UrlPerfilGoogle);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var resposta = await ClienteHttp.SendAsync(requisicao, cancellationToken);
        if (!resposta.IsSuccessStatusCode)
        {
            var erroPerfil = new HttpRequestException(
                "O endpoint de perfil recusou a solicitação.",
                null,
                resposta.StatusCode);
            throw new AutorizacaoOAuth2Exception(
                $"O Google não confirmou o endereço da conta ({(int)resposta.StatusCode}). Saia da conta e autorize novamente para conceder o acesso de perfil necessário.",
                erroPerfil);
        }

        await using var fluxo = await resposta.Content.ReadAsStreamAsync(cancellationToken);
        using var perfil = await JsonDocument.ParseAsync(fluxo, cancellationToken: cancellationToken);
        if (!perfil.RootElement.TryGetProperty("email", out var propriedadeEmail)
            || string.IsNullOrWhiteSpace(propriedadeEmail.GetString()))
        {
            throw new AutorizacaoOAuth2Exception(
                "O Google não retornou o endereço de e-mail da conta autorizada.",
                new InvalidDataException("A resposta de perfil não contém o campo email."));
        }

        return new CredencialEmailOAuth(propriedadeEmail.GetString()!, accessToken);
    }

    public async Task DesautorizarAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var armazenamento = CriarArmazenamentoTokens();

        try
        {
            await armazenamento.DeleteAsync<TokenResponse>(IdentificadorConta);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new AutorizacaoOAuth2Exception("Acesso negado ao remover a credencial OAuth local.", ex);
        }
        catch (IOException ex)
        {
            throw new AutorizacaoOAuth2Exception("Não foi possível remover a credencial OAuth local.", ex);
        }
    }

    public async Task<bool> TemAutorizacaoLocalAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var armazenamento = CriarArmazenamentoTokens();

        try
        {
            return await armazenamento.GetAsync<TokenResponse>(IdentificadorConta) != null;
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new AutorizacaoOAuth2Exception("Acesso negado ao consultar a credencial OAuth local.", ex);
        }
        catch (IOException ex)
        {
            throw new AutorizacaoOAuth2Exception("Não foi possível consultar a credencial OAuth local.", ex);
        }
    }

    public async Task<string?> ObterTokenAsync(bool interativo, CancellationToken cancellationToken = default)
    {
        var configuracao = ConfiguracaoOAuth.Carregar(_caminhoConfiguracao);
        if (configuracao == null)
        {
            if (interativo)
            {
                throw new InvalidOperationException(
                    "OAuth Client não configurado. Crie uma credencial do tipo Aplicativo para computador e preencha client_id e client_secret em oauth.local.json ao lado do executável. Sem client_id, o Google não pode abrir o consentimento do aplicativo.");
            }

            return null;
        }

        var pastaDadosAplicacao = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrWhiteSpace(pastaDadosAplicacao))
            throw new InvalidOperationException("A pasta de dados locais do usuário não está disponível.");

        var diretorioTokens = _diretorioTokens
            ?? Path.Combine(pastaDadosAplicacao, "PhishingDetector", "tokens");
        var armazenamento = new FileDataStore(diretorioTokens, fullPath: true);
        var segredosCliente = new ClientSecrets
        {
            ClientId = configuracao.ClientId,
            ClientSecret = configuracao.ClientSecret
        };

        try
        {
            if (interativo)
            {
                var inicializador = new GoogleAuthorizationCodeFlow.Initializer
                {
                    ClientSecrets = segredosCliente,
                    Prompt = "select_account"
                };
                var credencial = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                    inicializador,
                    Escopos,
                    IdentificadorConta,
                    cancellationToken,
                    armazenamento);
                return credencial.Token.AccessToken;
            }

            var fluxo = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
            {
                ClientSecrets = segredosCliente,
                Scopes = Escopos,
                DataStore = armazenamento
            });
            var tokenSalvo = await fluxo.LoadTokenAsync(IdentificadorConta, cancellationToken);
            if (tokenSalvo == null)
                return null;

            var credencialSalva = new UserCredential(fluxo, IdentificadorConta, tokenSalvo);
            if (tokenSalvo.IsStale
                && !await credencialSalva.RefreshTokenAsync(cancellationToken))
            {
                return null;
            }

            return credencialSalva.Token.AccessToken;
        }
        catch (TokenResponseException ex)
        {
            throw CriarErro("O provedor recusou a autorização OAuth2.", ex, configuracao);
        }
        catch (GoogleApiException ex)
        {
            throw CriarErro("O provedor não concluiu a autorização OAuth2.", ex, configuracao);
        }
        catch (HttpRequestException ex)
        {
            throw CriarErro("Não foi possível acessar o serviço de autorização OAuth2.", ex, configuracao);
        }
        catch (HttpListenerException ex)
        {
            throw CriarErro("Não foi possível iniciar o retorno local do fluxo OAuth2.", ex, configuracao);
        }
        catch (SocketException ex)
        {
            throw CriarErro("Não foi possível iniciar a conexão local do fluxo OAuth2.", ex, configuracao);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw CriarErro("Acesso negado ao armazenamento local do token OAuth2.", ex, configuracao);
        }
        catch (IOException ex)
        {
            throw CriarErro("Não foi possível acessar o armazenamento local do token OAuth2.", ex, configuracao);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw CriarErro("Ocorreu uma falha inesperada durante a autorização OAuth2.", ex, configuracao);
        }
    }

    private FileDataStore CriarArmazenamentoTokens()
    {
        var pastaDadosAplicacao = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrWhiteSpace(pastaDadosAplicacao) && _diretorioTokens == null)
            throw new InvalidOperationException("A pasta de dados locais do usuário não está disponível.");

        var diretorioTokens = _diretorioTokens
            ?? Path.Combine(pastaDadosAplicacao, "PhishingDetector", "tokens");
        return new FileDataStore(diretorioTokens, fullPath: true);
    }

    internal static AutorizacaoOAuth2Exception CriarErro(string mensagem, Exception excecao, ConfiguracaoOAuth configuracao)
    {
        var detalhe = excecao.Message
            .Replace(configuracao.ClientId, "[redigido]", StringComparison.Ordinal)
            .Replace(configuracao.ClientSecret, "[redigido]", StringComparison.Ordinal)
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Trim();
        if (string.IsNullOrWhiteSpace(detalhe))
            detalhe = "O provedor ou sistema não forneceu detalhes adicionais.";

        return new AutorizacaoOAuth2Exception(
            $"{mensagem} ({excecao.GetType().Name}): {detalhe}",
            excecao);
    }
}
