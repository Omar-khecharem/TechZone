using TechZone.Models;
using TechZone.ViewModels.Admin;

namespace TechZone.Interfaces
{
    public interface IVisitorService
    {
        Task TrackVisitAsync(SiteVisit visit, CancellationToken cancellationToken = default);

        Task SaveConsentAsync(CookieConsentRecord consent, CancellationToken cancellationToken = default);

        Task<PagedResult<SiteVisit>> GetVisitorsAsync(
            string? search,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default);

        Task<AdminVisitorStats> GetStatsAsync(CancellationToken cancellationToken = default);
    }
}
