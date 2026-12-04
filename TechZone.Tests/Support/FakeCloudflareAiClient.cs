using TechZone.Interfaces;
using TechZone.Models.Recommendations;

namespace TechZone.Tests.Support;

internal sealed class FakeCloudflareAiClient : ICloudflareAiClient
{
    public CloudflareAiResult Result { get; set; } = CloudflareAiResult.Success("{}");

    public Func<CloudflareAiRequest, CloudflareAiResult>? Handler { get; set; }

    public List<CloudflareAiRequest> Requests { get; } = new();

    public Task<CloudflareAiResult> GenerateAsync(
        CloudflareAiRequest request,
        CancellationToken cancellationToken = default)
    {
        Requests.Add(request);

        return Task.FromResult(Handler?.Invoke(request) ?? Result);
    }
}
