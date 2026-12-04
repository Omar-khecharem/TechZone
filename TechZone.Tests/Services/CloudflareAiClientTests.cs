using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TechZone.Models.Recommendations;
using TechZone.Options;
using TechZone.Services;
using TechZone.Tests.Support;

namespace TechZone.Tests.Services;

public sealed class CloudflareAiClientTests
{
    private const string Token = "test-token-not-real";
    private const string AccountId = "0123456789abcdef0123456789abcdef";
    private const string Model = "@cf/meta/test-model";

    [Fact]
    public async Task GenerateAsync_ConstruitUrlEtEntetes()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.OK,
            "{\"result\":{\"response\":\"Bonjour\"}}");
        var (client, _, _) = CreateClient(handler);

        var result = await client.GenerateAsync(new CloudflareAiRequest { Prompt = "Bonjour" });

        Assert.True(result.IsSuccess);
        Assert.Equal(
            $"https://api.cloudflare.com/client/v4/accounts/{AccountId}/ai/run/{Model}",
            handler.RequestUri?.ToString());
        Assert.Equal("Bearer", handler.Authorization?.Scheme);
        Assert.Equal(Token, handler.Authorization?.Parameter);
        Assert.Equal("application/json", handler.ContentType);
    }

    [Fact]
    public async Task GenerateAsync_ConstruitCorpsChat()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.OK,
            "{\"result\":{\"response\":\"Bonjour\"}}");
        var (client, _, _) = CreateClient(handler);

        var result = await client.GenerateAsync(new CloudflareAiRequest
        {
            Messages = new List<CloudflareAiMessage>
            {
                new() { Role = "system", Content = "Tu es un assistant." },
                new() { Role = "user", Content = "Je cherche un ordinateur." }
            },
            Temperature = 0.2,
            MaxTokens = 256
        });

        Assert.True(result.IsSuccess);

        using var document = JsonDocument.Parse(handler.RequestBody!);
        var root = document.RootElement;

        Assert.False(root.TryGetProperty("prompt", out _));
        Assert.Equal(0.2, root.GetProperty("temperature").GetDouble(), 3);
        Assert.Equal(256, root.GetProperty("max_tokens").GetInt32());

        var messages = root.GetProperty("messages");
        Assert.Equal(2, messages.GetArrayLength());
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal("Tu es un assistant.", messages[0].GetProperty("content").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
        Assert.Equal("Je cherche un ordinateur.", messages[1].GetProperty("content").GetString());
    }

    [Fact]
    public async Task GenerateAsync_ConstruitCorpsPrompt()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.OK,
            "{\"result\":{\"response\":\"Bonjour\"}}");
        var (client, _, _) = CreateClient(handler);

        var result = await client.GenerateAsync(new CloudflareAiRequest { Prompt = "Bonjour" });

        Assert.True(result.IsSuccess);

        using var document = JsonDocument.Parse(handler.RequestBody!);
        var root = document.RootElement;

        Assert.Equal("Bonjour", root.GetProperty("prompt").GetString());
        Assert.False(root.TryGetProperty("messages", out _));
    }

    [Theory]
    [InlineData("{\"result\":{\"response\":\"Bonjour\"}}")]
    [InlineData("{\"result\":{\"text\":\"Bonjour\"}}")]
    [InlineData("{\"result\":{\"generated_text\":\"Bonjour\"}}")]
    [InlineData("{\"result\":{\"choices\":[{\"message\":{\"content\":\"Bonjour\"}}]}}")]
    [InlineData("{\"result\":\"Bonjour\"}")]
    [InlineData("{\"response\":\"Bonjour\"}")]
    public async Task GenerateAsync_DeserialiseLesFormatsDeReponseSupportes(string responseBody)
    {
        var handler = new RecordingHttpMessageHandler(HttpStatusCode.OK, responseBody);
        var (client, _, _) = CreateClient(handler);

        var result = await client.GenerateAsync(new CloudflareAiRequest { Prompt = "Bonjour" });

        Assert.True(result.IsSuccess);
        Assert.Equal("Bonjour", result.Text);
        Assert.Equal(CloudflareAiErrorCode.None, result.ErrorCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, CloudflareAiErrorCode.InvalidRequest)]
    [InlineData(HttpStatusCode.Unauthorized, CloudflareAiErrorCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden, CloudflareAiErrorCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound, CloudflareAiErrorCode.NotFound)]
    [InlineData(HttpStatusCode.RequestTimeout, CloudflareAiErrorCode.Timeout)]
    [InlineData(HttpStatusCode.TooManyRequests, CloudflareAiErrorCode.RateLimited)]
    [InlineData(HttpStatusCode.InternalServerError, CloudflareAiErrorCode.Unavailable)]
    [InlineData(HttpStatusCode.BadGateway, CloudflareAiErrorCode.Unavailable)]
    [InlineData(HttpStatusCode.ServiceUnavailable, CloudflareAiErrorCode.Unavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout, CloudflareAiErrorCode.Unavailable)]
    public async Task GenerateAsync_GereLesErreursHttp(
        HttpStatusCode statusCode,
        CloudflareAiErrorCode expectedErrorCode)
    {
        var handler = new RecordingHttpMessageHandler(statusCode, "{\"errors\":[{\"message\":\"détail interne\"}]}");
        var (client, _, _) = CreateClient(handler);

        var result = await client.GenerateAsync(new CloudflareAiRequest { Prompt = "Bonjour" });

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedErrorCode, result.ErrorCode);
        Assert.Equal((int)statusCode, result.StatusCode);
        Assert.DoesNotContain("détail interne", result.ErrorMessage);
    }

    [Theory]
    [InlineData("not-json", CloudflareAiErrorCode.InvalidResponse)]
    [InlineData("{\"success\":false}", CloudflareAiErrorCode.InvalidResponse)]
    [InlineData("{\"result\":{}}", CloudflareAiErrorCode.EmptyResponse)]
    [InlineData("{\"result\":{\"response\":\"   \"}}", CloudflareAiErrorCode.EmptyResponse)]
    public async Task GenerateAsync_GereLesReponsesInvalides(
        string responseBody,
        CloudflareAiErrorCode expectedErrorCode)
    {
        var handler = new RecordingHttpMessageHandler(HttpStatusCode.OK, responseBody);
        var (client, _, _) = CreateClient(handler);

        var result = await client.GenerateAsync(new CloudflareAiRequest { Prompt = "Bonjour" });

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedErrorCode, result.ErrorCode);
    }

    [Fact]
    public async Task GenerateAsync_Timeout_RetourneTimeout()
    {
        var handler = new RecordingHttpMessageHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    "{\"result\":{\"response\":\"Trop tard\"}}",
                    Encoding.UTF8,
                    "application/json")
            };
        });
        var (client, _, _) = CreateClient(handler, CreateOptions(timeoutSeconds: 1));

        var result = await client.GenerateAsync(new CloudflareAiRequest { Prompt = "Bonjour" });

        Assert.False(result.IsSuccess);
        Assert.Equal(CloudflareAiErrorCode.Timeout, result.ErrorCode);
    }

    [Fact]
    public async Task GenerateAsync_Desactive_NeFaitAucunAppelReseau()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.OK,
            "{\"result\":{\"response\":\"Bonjour\"}}");
        var (client, _, _) = CreateClient(handler, CreateOptions(enabled: false));

        var result = await client.GenerateAsync(new CloudflareAiRequest { Prompt = "Bonjour" });

        Assert.False(result.IsSuccess);
        Assert.Equal(CloudflareAiErrorCode.Disabled, result.ErrorCode);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task GenerateAsync_RequeteInvalide_NeFaitAucunAppelReseau()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.OK,
            "{\"result\":{\"response\":\"Bonjour\"}}");
        var (client, _, _) = CreateClient(handler);

        var result = await client.GenerateAsync(new CloudflareAiRequest
        {
            Prompt = "Bonjour",
            Messages = new List<CloudflareAiMessage>
            {
                new() { Role = "user", Content = "Bonjour" }
            }
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(CloudflareAiErrorCode.InvalidRequest, result.ErrorCode);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task GenerateAsync_ErreurHttp_NeJournalisePasLeToken()
    {
        var handler = new RecordingHttpMessageHandler(
            HttpStatusCode.Unauthorized,
            "{\"errors\":[{\"message\":\"invalid token\"}]}");
        var (client, _, logger) = CreateClient(handler);

        var result = await client.GenerateAsync(new CloudflareAiRequest { Prompt = "Bonjour" });

        var logs = string.Join(Environment.NewLine, logger.Messages);

        Assert.False(result.IsSuccess);
        Assert.Equal(CloudflareAiErrorCode.Unauthorized, result.ErrorCode);
        Assert.Contains("401", logs);
        Assert.DoesNotContain(Token, logs);
        Assert.DoesNotContain(Token, result.ErrorMessage);
    }

    [Fact]
    public async Task GenerateAsync_IndisponibiliteReseau_RetourneUnavailable()
    {
        var handler = new RecordingHttpMessageHandler((_, _) =>
            throw new HttpRequestException("Connexion impossible."));
        var (client, _, logger) = CreateClient(handler);

        var result = await client.GenerateAsync(new CloudflareAiRequest { Prompt = "Bonjour" });

        Assert.False(result.IsSuccess);
        Assert.Equal(CloudflareAiErrorCode.Unavailable, result.ErrorCode);
        Assert.DoesNotContain(Token, string.Join(Environment.NewLine, logger.Messages));
    }

    private static CloudflareAiOptions CreateOptions(bool enabled = true, int timeoutSeconds = 5)
    {
        return new CloudflareAiOptions
        {
            Enabled = enabled,
            AccountId = AccountId,
            ApiToken = Token,
            Model = Model,
            BaseUrl = "https://api.cloudflare.com/client/v4/",
            TimeoutSeconds = timeoutSeconds
        };
    }

    private static (
        CloudflareAiClient Client,
        RecordingHttpMessageHandler Handler,
        RecordingLogger<CloudflareAiClient> Logger) CreateClient(
        RecordingHttpMessageHandler handler,
        CloudflareAiOptions? options = null)
    {
        var logger = new RecordingLogger<CloudflareAiClient>();
        var httpClient = new HttpClient(handler);
        var client = new CloudflareAiClient(httpClient, Microsoft.Extensions.Options.Options.Create(options ?? CreateOptions()), logger);

        return (client, handler, logger);
    }
}
