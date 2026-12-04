using TechZone.Models.Recommendations;

namespace TechZone.Interfaces
{
    public interface IProductSelector
    {
        Task<IReadOnlyList<ProductCandidate>> SelectCandidatesAsync(
            NeedProfile profile,
            CancellationToken cancellationToken = default);
    }
}
