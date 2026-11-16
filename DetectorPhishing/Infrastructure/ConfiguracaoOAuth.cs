using System.Text.Json;
using System.Text.Json.Serialization;

namespace DetectorPhishing.Infrastructure;

public sealed class ConfiguracaoOAuth
{
    [JsonPropertyName("client_id")]
    public string ClientId { get; init; } = string.Empty;

    [JsonPropertyName("client_secret")]
    public string ClientSecret { get; init; } = string.Empty;

    public static ConfiguracaoOAuth? Carregar(string? caminho = null)
    {
        caminho ??= Path.Combine(AppContext.BaseDirectory, "oauth.local.json");
        if (!File.Exists(caminho))
            return null;

        try
        {
            var json = File.ReadAllText(caminho);
            var configuracao = JsonSerializer.Deserialize<ConfiguracaoOAuth>(json);
            if (configuracao == null
                || string.IsNullOrWhiteSpace(configuracao.ClientId)
                || string.IsNullOrWhiteSpace(configuracao.ClientSecret))
            {
                return null;
            }

            return new ConfiguracaoOAuth
            {
                ClientId = configuracao.ClientId.Trim(),
                ClientSecret = configuracao.ClientSecret.Trim()
            };
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
