using TechZone.Domain.Recommendations;

namespace TechZone.Application.Abstractions.TechZoneMagic
{
    public interface IProductSelector
    {
        Task<IReadOnlyList<ProductCandidate>> SelectCandidatesAsync(
            NeedProfile profile,
            CancellationToken cancellationToken = default);
    }
}
