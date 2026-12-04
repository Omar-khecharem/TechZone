using TechZone.Interfaces;
using TechZone.Models.Recommendations;

namespace TechZone.Tests.Support;

internal sealed class StubNeedInterpreter : INeedInterpreter
{
    public NeedProfile Profile { get; set; } = new();

    public Exception? Exception { get; set; }

    public Task<NeedProfile> InterpretAsync(
        MagicRequest request,
        CancellationToken cancellationToken = default)
    {
        return Exception is null
            ? Task.FromResult(Profile)
            : Task.FromException<NeedProfile>(Exception);
    }
}

internal sealed class StubProductSelector : IProductSelector
{
    public IReadOnlyList<ProductCandidate> Candidates { get; set; } = Array.Empty<ProductCandidate>();

    public Exception? Exception { get; set; }

    public Task<IReadOnlyList<ProductCandidate>> SelectCandidatesAsync(
        NeedProfile profile,
        CancellationToken cancellationToken = default)
    {
        return Exception is null
            ? Task.FromResult(Candidates)
            : Task.FromException<IReadOnlyList<ProductCandidate>>(Exception);
    }
}

internal sealed class StubRecommendationAssembler : IRecommendationAssembler
{
    public AiSelectionResponse? Selection { get; set; }

    public Exception? Exception { get; set; }

    public int Calls { get; private set; }

    public MagicSelectionGuidance? LastGuidance { get; private set; }

    public Task<AiSelectionResponse?> TrySelectAsync(
        NeedProfile profile,
        IReadOnlyList<ProductCandidate> candidates,
        CancellationToken cancellationToken = default,
        MagicSelectionGuidance? guidance = null)
    {
        Calls++;
        LastGuidance = guidance;

        return Exception is null
            ? Task.FromResult(Selection)
            : Task.FromException<AiSelectionResponse?>(Exception);
    }
}
