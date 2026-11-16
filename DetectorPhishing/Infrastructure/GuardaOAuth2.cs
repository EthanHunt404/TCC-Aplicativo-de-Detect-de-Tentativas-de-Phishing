using System.Net;
using System.Net.Http;
using System.Net.Sockets;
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
    private static readonly string[] Escopos = { "https://mail.google.com/" };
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

    public async Task<string?> ObterTokenAsync(bool interativo, CancellationToken cancellationToken = default)
    {
        var configuracao = ConfiguracaoOAuth.Carregar(_caminhoConfiguracao);
        if (configuracao == null)
            return null;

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
            throw new AutorizacaoOAuth2Exception("O provedor recusou a autorização OAuth2.", ex);
        }
        catch (GoogleApiException ex)
        {
            throw new AutorizacaoOAuth2Exception("O provedor não concluiu a autorização OAuth2.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new AutorizacaoOAuth2Exception("Não foi possível acessar o serviço de autorização OAuth2.", ex);
        }
        catch (HttpListenerException ex)
        {
            throw new AutorizacaoOAuth2Exception("Não foi possível iniciar o retorno local do fluxo OAuth2.", ex);
        }
        catch (SocketException ex)
        {
            throw new AutorizacaoOAuth2Exception("Não foi possível iniciar a conexão local do fluxo OAuth2.", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new AutorizacaoOAuth2Exception("Acesso negado ao armazenamento local do token OAuth2.", ex);
        }
        catch (IOException ex)
        {
            throw new AutorizacaoOAuth2Exception("Não foi possível acessar o armazenamento local do token OAuth2.", ex);
        }
    }
}
