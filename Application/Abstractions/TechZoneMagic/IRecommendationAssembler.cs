using TechZone.Domain.Recommendations;

namespace TechZone.Application.Abstractions.TechZoneMagic
{
    public interface IRecommendationAssembler
    {
        Task<AiSelectionResponse?> TrySelectAsync(
            NeedProfile profile,
            IReadOnlyList<ProductCandidate> candidates,
            CancellationToken cancellationToken = default,
            MagicSelectionGuidance? guidance = null);
    }
}
