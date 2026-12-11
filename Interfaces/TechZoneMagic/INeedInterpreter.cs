using TechZone.Models.Recommendations;

namespace TechZone.Interfaces.TechZoneMagic
{
    public interface INeedInterpreter
    {
        Task<NeedProfile> InterpretAsync(
            MagicRequest request,
            CancellationToken cancellationToken = default);
    }
}
