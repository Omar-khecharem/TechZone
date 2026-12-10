using TechZone.Domain.Recommendations;

namespace TechZone.Application.Abstractions.TechZoneMagic
{
    public interface ITechZoneMagicService
    {
        Task<RecommendationResult> RecommendAsync(
            MagicRequest request,
            CancellationToken cancellationToken = default);

        Task<MagicAdjustmentResult> AdjustAsync(
            MagicAdjustmentContext context,
            MagicAdjustment adjustment,
            CancellationToken cancellationToken = default);
    }
}
