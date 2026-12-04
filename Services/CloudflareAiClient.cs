using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TechZone.Interfaces;
using TechZone.Models.Recommendations;
using TechZone.Options;

namespace TechZone.Services
{
    public sealed class CloudflareAiClient : ICloudflareAiClient
    {
        private static readonly HashSet<string> AllowedRoles = new(StringComparer.OrdinalIgnoreCase)
        {
            "system",
            "user",
            "assistant"
        };

        private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

        private readonly HttpClient _httpClient;
        private readonly CloudflareAiOptions _options;
        private readonly ILogger<CloudflareAiClient> _logger;

        public CloudflareAiClient(
            HttpClient httpClient,
            IOptions<CloudflareAiOptions> options,
            ILogger<CloudflareAiClient> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<CloudflareAiResult> GenerateAsync(
            CloudflareAiRequest request,
            CancellationToken cancellationToken = default)
        {
            if (!_options.Enabled)
            {
                return CloudflareAiResult.Failure(
                    CloudflareAiErrorCode.Disabled,
                    "Cloudflare Workers AI est désactivé.");
            }

            if (!HasRequiredSettings())
            {
                return CloudflareAiResult.Failure(
                    CloudflareAiErrorCode.InvalidRequest,
                    "La configuration Cloudflare Workers AI est incomplète.");
            }

            if (request is null)
            {
                return CloudflareAiResult.Failure(
                    CloudflareAiErrorCode.InvalidRequest,
                    "La requête Cloudflare est invalide.");
            }

            var payload = BuildPayload(request);

            if (payload is null)
            {
                return CloudflareAiResult.Failure(
                    CloudflareAiErrorCode.InvalidRequest,
                    "La requête Cloudflare est invalide.");
            }

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildRequestUri());
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiToken);
            httpRequest.Content = new StringContent(
                JsonSerializer.Serialize(payload, SerializerOptions),
                Encoding.UTF8,
                "application/json");

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(GetTimeoutSeconds()));

            try
            {
                using var response = await _httpClient.SendAsync(
                    httpRequest,
                    HttpCompletionOption.ResponseHeadersRead,
                    timeoutCts.Token);

                if (!response.IsSuccessStatusCode)
                {
                    var errorCode = MapStatusCode(response.StatusCode);
                    _logger.LogWarning(
                        "Cloudflare Workers AI a retourné le statut {StatusCode} ({ErrorCode}).",
                        (int)response.StatusCode,
                        errorCode);

                    return CloudflareAiResult.Failure(
                        errorCode,
                        GetMessage(errorCode),
                        (int)response.StatusCode);
                }

                await using var responseStream = await response.Content.ReadAsStreamAsync(timeoutCts.Token);
                using var document = await JsonDocument.ParseAsync(
                    responseStream,
                    cancellationToken: timeoutCts.Token);

                if (document.RootElement.ValueKind == JsonValueKind.Object &&
                    document.RootElement.TryGetProperty("success", out var success) &&
                    success.ValueKind == JsonValueKind.False)
                {
                    _logger.LogWarning("Cloudflare Workers AI a retourné une réponse en échec.");
                    return CloudflareAiResult.Failure(
                        CloudflareAiErrorCode.InvalidResponse,
                        GetMessage(CloudflareAiErrorCode.InvalidResponse));
                }

                var text = ExtractText(document.RootElement);

                if (string.IsNullOrWhiteSpace(text))
                {
                    _logger.LogWarning("Cloudflare Workers AI n'a retourné aucun texte exploitable.");
                    return CloudflareAiResult.Failure(
                        CloudflareAiErrorCode.EmptyResponse,
                        GetMessage(CloudflareAiErrorCode.EmptyResponse));
                }

                return CloudflareAiResult.Success(text.Trim());
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(
                    "Cloudflare Workers AI a dépassé le délai de {TimeoutSeconds} secondes.",
                    GetTimeoutSeconds());

                return CloudflareAiResult.Failure(
                    CloudflareAiErrorCode.Timeout,
                    GetMessage(CloudflareAiErrorCode.Timeout));
            }
            catch (HttpRequestException exception)
            {
                _logger.LogWarning(
                    "Cloudflare Workers AI est indisponible ({ExceptionType}).",
                    exception.GetType().Name);

                return CloudflareAiResult.Failure(
                    CloudflareAiErrorCode.Unavailable,
                    GetMessage(CloudflareAiErrorCode.Unavailable));
            }
            catch (IOException exception)
            {
                _logger.LogWarning(
                    "La réponse Cloudflare Workers AI est illisible ({ExceptionType}).",
                    exception.GetType().Name);

                return CloudflareAiResult.Failure(
                    CloudflareAiErrorCode.Unavailable,
                    GetMessage(CloudflareAiErrorCode.Unavailable));
            }
            catch (JsonException)
            {
                _logger.LogWarning("Cloudflare Workers AI a retourné une réponse JSON invalide.");
                return CloudflareAiResult.Failure(
                    CloudflareAiErrorCode.InvalidResponse,
                    GetMessage(CloudflareAiErrorCode.InvalidResponse));
            }
        }

        private bool HasRequiredSettings()
        {
            return !string.IsNullOrWhiteSpace(_options.AccountId) &&
                   !string.IsNullOrWhiteSpace(_options.ApiToken) &&
                   !string.IsNullOrWhiteSpace(_options.Model) &&
                   Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out var baseUri) &&
                   baseUri.Scheme == Uri.UriSchemeHttps;
        }

        private int GetTimeoutSeconds()
        {
            return _options.TimeoutSeconds > 0 ? _options.TimeoutSeconds : 10;
        }

        private string BuildRequestUri()
        {
            var baseUrl = _options.BaseUrl.TrimEnd('/');
            var accountId = Uri.EscapeDataString(_options.AccountId);
            var model = _options.Model.Trim('/');

            return $"{baseUrl}/accounts/{accountId}/ai/run/{model}";
        }

        private static Dictionary<string, object?>? BuildPayload(CloudflareAiRequest request)
        {
            var hasPrompt = !string.IsNullOrWhiteSpace(request.Prompt);
            var hasMessages = request.Messages is { Count: > 0 };

            if (hasPrompt == hasMessages)
            {
                return null;
            }

            var payload = new Dictionary<string, object?>();

            if (hasPrompt)
            {
                payload["prompt"] = request.Prompt!.Trim();
            }
            else
            {
                var messages = new List<Dictionary<string, string>>();

                foreach (var message in request.Messages!)
                {
                    if (string.IsNullOrWhiteSpace(message.Role) ||
                        string.IsNullOrWhiteSpace(message.Content))
                    {
                        return null;
                    }

                    var role = message.Role.Trim().ToLowerInvariant();

                    if (!AllowedRoles.Contains(role))
                    {
                        return null;
                    }

                    messages.Add(new Dictionary<string, string>
                    {
                        ["role"] = role,
                        ["content"] = message.Content.Trim()
                    });
                }

                payload["messages"] = messages;
            }

            if (request.Temperature.HasValue)
            {
                if (request.Temperature is < 0 or > 2)
                {
                    return null;
                }

                payload["temperature"] = request.Temperature.Value;
            }

            if (request.MaxTokens.HasValue)
            {
                if (request.MaxTokens <= 0)
                {
                    return null;
                }

                payload["max_tokens"] = request.MaxTokens.Value;
            }

            return payload;
        }

        private static CloudflareAiErrorCode MapStatusCode(HttpStatusCode statusCode)
        {
            return statusCode switch
            {
                HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity => CloudflareAiErrorCode.InvalidRequest,
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => CloudflareAiErrorCode.Unauthorized,
                HttpStatusCode.NotFound => CloudflareAiErrorCode.NotFound,
                HttpStatusCode.RequestTimeout => CloudflareAiErrorCode.Timeout,
                HttpStatusCode.TooManyRequests => CloudflareAiErrorCode.RateLimited,
                HttpStatusCode.InternalServerError or
                HttpStatusCode.BadGateway or
                HttpStatusCode.ServiceUnavailable or
                HttpStatusCode.GatewayTimeout => CloudflareAiErrorCode.Unavailable,
                _ when (int)statusCode >= 500 => CloudflareAiErrorCode.Unavailable,
                _ => CloudflareAiErrorCode.HttpError
            };
        }

        private static string GetMessage(CloudflareAiErrorCode errorCode)
        {
            return errorCode switch
            {
                CloudflareAiErrorCode.Disabled => "Cloudflare Workers AI est désactivé.",
                CloudflareAiErrorCode.InvalidRequest => "La requête Cloudflare est invalide.",
                CloudflareAiErrorCode.Unauthorized => "L'authentification Cloudflare a échoué.",
                CloudflareAiErrorCode.NotFound => "Le modèle ou le compte Cloudflare est introuvable.",
                CloudflareAiErrorCode.RateLimited => "Cloudflare limite temporairement les requêtes.",
                CloudflareAiErrorCode.Timeout => "Cloudflare n'a pas répondu à temps.",
                CloudflareAiErrorCode.Unavailable => "Cloudflare Workers AI est temporairement indisponible.",
                CloudflareAiErrorCode.InvalidResponse => "La réponse de Cloudflare est invalide.",
                CloudflareAiErrorCode.EmptyResponse => "Cloudflare n'a retourné aucun texte exploitable.",
                _ => "Cloudflare a retourné une erreur."
            };
        }

        private static string? ExtractText(JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.String)
            {
                return element.GetString();
            }

            if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                {
                    var text = ExtractText(item);

                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        return text;
                    }
                }

                return null;
            }

            if (element.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (element.TryGetProperty("result", out var result))
            {
                var text = ExtractText(result);

                if (!string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }
            }

            foreach (var propertyName in new[] { "response", "text", "output_text", "generated_text" })
            {
                if (element.TryGetProperty(propertyName, out var value) &&
                    value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString();
                }
            }

            if (element.TryGetProperty("content", out var content))
            {
                var text = ExtractText(content);

                if (!string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }
            }

            if (element.TryGetProperty("choices", out var choices) &&
                choices.ValueKind == JsonValueKind.Array)
            {
                foreach (var choice in choices.EnumerateArray())
                {
                    if (choice.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    if (choice.TryGetProperty("message", out var message))
                    {
                        var text = ExtractText(message);

                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            return text;
                        }
                    }

                    if (choice.TryGetProperty("text", out var choiceText) &&
                        choiceText.ValueKind == JsonValueKind.String)
                    {
                        return choiceText.GetString();
                    }
                }
            }

            return null;
        }
    }
}
