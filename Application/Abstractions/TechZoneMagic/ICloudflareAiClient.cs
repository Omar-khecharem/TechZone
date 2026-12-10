using TechZone.Domain.Recommendations;

namespace TechZone.Application.Abstractions.TechZoneMagic
{
    public interface ICloudflareAiClient
    {
        Task<CloudflareAiResult> GenerateAsync(
            CloudflareAiRequest request,
            CancellationToken cancellationToken = default);
    }
}
