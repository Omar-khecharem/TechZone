using TechZone.Domain.Recommendations;

namespace TechZone.Application.Abstractions.TechZoneMagic
{
    public interface INeedInterpreter
    {
        Task<NeedProfile> InterpretAsync(
            MagicRequest request,
            CancellationToken cancellationToken = default);
    }
}
