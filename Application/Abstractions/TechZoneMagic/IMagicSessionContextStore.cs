using TechZone.Domain.Recommendations;

namespace TechZone.Application.Abstractions.TechZoneMagic
{
    public interface IMagicSessionContextStore
    {
        MagicSessionContext? Get();

        void Set(MagicSessionContext context);

        void Clear();
    }
}
