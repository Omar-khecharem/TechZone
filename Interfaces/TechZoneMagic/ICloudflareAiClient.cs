using TechZone.Models.Recommendations;

namespace TechZone.Interfaces.TechZoneMagic
{
    public interface ICloudflareAiClient
    {
        Task<CloudflareAiResult> GenerateAsync(
            CloudflareAiRequest request,
            CancellationToken cancellationToken = default);
    }
}
