using TechZone.Models.Recommendations;

namespace TechZone.Interfaces.TechZoneMagic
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
