using TechZone.Models.Recommendations;

namespace TechZone.Interfaces
{
    public interface IMagicSessionContextStore
    {
        MagicSessionContext? Get();

        void Set(MagicSessionContext context);

        void Clear();
    }
}
