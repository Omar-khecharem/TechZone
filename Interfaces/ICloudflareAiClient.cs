using TechZone.Models.Recommendations;

namespace TechZone.Interfaces
{
    public interface ICloudflareAiClient
    {
        Task<CloudflareAiResult> GenerateAsync(
            CloudflareAiRequest request,
            CancellationToken cancellationToken = default);
    }
}
