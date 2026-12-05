using Microsoft.EntityFrameworkCore;
using TechZone.Data;
using TechZone.Interfaces;
using TechZone.Models;
using TechZone.ViewModels.Admin;

namespace TechZone.Services
{
    public class VisitorService : IVisitorService
    {
        private readonly ApplicationDbContext _dbContext;

        public VisitorService(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task TrackVisitAsync(SiteVisit visit, CancellationToken cancellationToken = default)
        {
            _dbContext.SiteVisits.Add(visit);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task SaveConsentAsync(CookieConsentRecord consent, CancellationToken cancellationToken = default)
        {
            var existing = await _dbContext.CookieConsents
                .FirstOrDefaultAsync(item => item.VisitorId == consent.VisitorId, cancellationToken);

            if (existing is null)
            {
                consent.CreatedAt = DateTime.UtcNow;
                consent.UpdatedAt = DateTime.UtcNow;
                _dbContext.CookieConsents.Add(consent);
            }
            else
            {
                existing.Necessary = consent.Necessary;
                existing.Analytics = consent.Analytics;
                existing.Marketing = consent.Marketing;
                existing.Preferences = consent.Preferences;
                existing.Version = consent.Version;
                existing.IpAddress = consent.IpAddress;
                existing.UserAgent = consent.UserAgent;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<PagedResult<SiteVisit>> GetVisitorsAsync(
            string? search,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var query = _dbContext.SiteVisits.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(visit =>
                    (visit.IpAddress != null && visit.IpAddress.Contains(term)) ||
                    (visit.Path != null && visit.Path.Contains(term)) ||
                    (visit.DeviceType != null && visit.DeviceType.Contains(term)) ||
                    (visit.Browser != null && visit.Browser.Contains(term)) ||
                    (visit.Platform != null && visit.Platform.Contains(term)) ||
                    (visit.Country != null && visit.Country.Contains(term)) ||
                    (visit.UserId != null && visit.UserId.Contains(term)));
            }

            var total = await query.CountAsync(cancellationToken);
            var safePageSize = pageSize <= 0 ? 25 : pageSize;
            var safePage = page < 1 ? 1 : page;

            var items = await query
                .OrderByDescending(visit => visit.VisitedAt)
                .Skip((safePage - 1) * safePageSize)
                .Take(safePageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<SiteVisit>
            {
                Items = items,
                Page = safePage,
                PageSize = safePageSize,
                TotalCount = total
            };
        }

        public async Task<AdminVisitorStats> GetStatsAsync(CancellationToken cancellationToken = default)
        {
            var startOfDay = DateTime.Now.Date.ToUniversalTime();

            var totalVisits = await _dbContext.SiteVisits.CountAsync(cancellationToken);
            var uniqueVisitors = await _dbContext.SiteVisits
                .Select(visit => visit.VisitorId)
                .Distinct()
                .CountAsync(cancellationToken);
            var todayVisits = await _dbContext.SiteVisits
                .CountAsync(visit => visit.VisitedAt >= startOfDay, cancellationToken);
            var cookieConsents = await _dbContext.CookieConsents.CountAsync(cancellationToken);

            return new AdminVisitorStats
            {
                TotalVisits = totalVisits,
                UniqueVisitors = uniqueVisitors,
                TodayVisits = todayVisits,
                CookieConsents = cookieConsents
            };
        }
    }
}
