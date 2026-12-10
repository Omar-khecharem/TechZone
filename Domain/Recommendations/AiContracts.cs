using System.Text.Json.Serialization;

namespace TechZone.Domain.Recommendations
{
    public sealed class CloudflareAiRequest
    {
        public string? Prompt { get; init; }

        public IReadOnlyList<CloudflareAiMessage>? Messages { get; init; }

        public double? Temperature { get; init; }

        public int? MaxTokens { get; init; }
    }

    public sealed class CloudflareAiMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; init; } = "user";

        [JsonPropertyName("content")]
        public string Content { get; init; } = string.Empty;
    }

    public sealed class AiSelectionResponse
    {
        [JsonPropertyName("resumeBesoin")]
        public string? ResumeBesoin { get; set; }

        [JsonPropertyName("explicationGlobale")]
        public string? ExplicationGlobale { get; set; }

        [JsonPropertyName("produits")]
        public List<AiSelectedProduct> Produits { get; set; } = new();
    }

    public sealed class AiSelectedProduct
    {
        [JsonPropertyName("productId")]
        public int ProductId { get; set; }

        [JsonPropertyName("justification")]
        public string? Justification { get; set; }

        [JsonPropertyName("role")]
        public string? Role { get; set; }
    }

    public enum CloudflareAiErrorCode
    {
        None,
        Disabled,
        InvalidRequest,
        Unauthorized,
        NotFound,
        RateLimited,
        Timeout,
        Unavailable,
        InvalidResponse,
        EmptyResponse,
        HttpError
    }

    public sealed class CloudflareAiResult
    {
        public bool IsSuccess => ErrorCode == CloudflareAiErrorCode.None && !string.IsNullOrWhiteSpace(Text);

        public string? Text { get; init; }

        public CloudflareAiErrorCode ErrorCode { get; init; }

        public string? ErrorMessage { get; init; }

        public int? StatusCode { get; init; }

        public static CloudflareAiResult Success(string text)
        {
            return new CloudflareAiResult
            {
                Text = text,
                ErrorCode = CloudflareAiErrorCode.None
            };
        }

        public static CloudflareAiResult Failure(
            CloudflareAiErrorCode errorCode,
            string errorMessage,
            int? statusCode = null)
        {
            return new CloudflareAiResult
            {
                ErrorCode = errorCode,
                ErrorMessage = errorMessage,
                StatusCode = statusCode
            };
        }
    }
}
