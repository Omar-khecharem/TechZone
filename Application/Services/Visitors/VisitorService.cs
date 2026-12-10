using Microsoft.EntityFrameworkCore;
using TechZone.Infrastructure.Persistence;
using TechZone.Application.Dtos.Admin;

namespace TechZone.Application.Services.Visitors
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

            var authenticatedVisits = await _dbContext.SiteVisits
                .CountAsync(visit => visit.IsAuthenticated, cancellationToken);
            var connectedVisitors = await _dbContext.SiteVisits
                .Where(visit => visit.IsAuthenticated)
                .Select(visit => visit.VisitorId)
                .Distinct()
                .CountAsync(cancellationToken);
            var lastVisitAt = await _dbContext.SiteVisits
                .OrderByDescending(visit => visit.VisitedAt)
                .Select(visit => (DateTime?)visit.VisitedAt)
                .FirstOrDefaultAsync(cancellationToken);

            var dailyStart = DateTime.UtcNow.Date.AddDays(-13);
            var dailyRaw = await _dbContext.SiteVisits
                .Where(visit => visit.VisitedAt >= dailyStart)
                .GroupBy(visit => visit.VisitedAt.Date)
                .Select(group => new { Day = group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken);
            var dailyLookup = dailyRaw.ToDictionary(item => item.Day, item => item.Count);

            var dailyVisits = new List<VisitorTrendPoint>();
            for (var offset = 0; offset < 14; offset++)
            {
                var day = dailyStart.AddDays(offset);
                dailyVisits.Add(new VisitorTrendPoint
                {
                    Date = day,
                    Label = day.ToString("dd/MM"),
                    Count = dailyLookup.TryGetValue(day, out var dayCount) ? dayCount : 0,
                    IsCurrent = offset == 13
                });
            }

            var deviceRaw = await _dbContext.SiteVisits
                .GroupBy(visit => visit.DeviceType)
                .Select(group => new { Label = group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken);

            var browserRaw = await _dbContext.SiteVisits
                .GroupBy(visit => visit.Browser)
                .Select(group => new { Label = group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken);

            var countryRaw = await _dbContext.SiteVisits
                .GroupBy(visit => visit.Country)
                .Select(group => new { Label = group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken);

            var pageRaw = await _dbContext.SiteVisits
                .GroupBy(visit => visit.Path)
                .Select(group => new { Label = group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken);

            return new AdminVisitorStats
            {
                TotalVisits = totalVisits,
                UniqueVisitors = uniqueVisitors,
                TodayVisits = todayVisits,
                CookieConsents = cookieConsents,
                AuthenticatedVisits = authenticatedVisits,
                AnonymousVisits = Math.Max(0, totalVisits - authenticatedVisits),
                ConnectedVisitors = connectedVisitors,
                LastVisitAt = lastVisitAt,
                DailyVisits = dailyVisits,
                Devices = BuildBreakdown(deviceRaw.Select(item => (item.Label, item.Count)), 6, "Inconnu"),
                Browsers = BuildBreakdown(browserRaw.Select(item => (item.Label, item.Count)), 6, "Inconnu"),
                Countries = BuildBreakdown(countryRaw.Select(item => (item.Label, item.Count)), 6, "Inconnu"),
                TopPages = BuildPages(pageRaw.Select(item => (item.Label, item.Count)), 8, totalVisits)
            };
        }

        public async Task<int> DeleteAllAsync(CancellationToken cancellationToken = default)
        {
            var total = await _dbContext.SiteVisits.CountAsync(cancellationToken);

            if (total == 0)
            {
                return 0;
            }

            await _dbContext.SiteVisits.ExecuteDeleteAsync(cancellationToken);
            return total;
        }

        private static readonly string[] Palette =
        {
            "#2563eb", "#7c3aed", "#0ea5e9", "#10b981", "#f59e0b", "#ef4444", "#64748b"
        };

        private static List<VisitorBreakdownItem> BuildBreakdown(
            IEnumerable<(string? Label, int Count)> rows,
            int take,
            string fallback)
        {
            var merged = rows
                .Select(row => new
                {
                    Label = string.IsNullOrWhiteSpace(row.Label) ? fallback : row.Label!,
                    row.Count
                })
                .GroupBy(row => row.Label, StringComparer.OrdinalIgnoreCase)
                .Select(group => new { Label = group.Key, Count = group.Sum(row => row.Count) })
                .OrderByDescending(row => row.Count)
                .Take(take)
                .ToList();

            var total = merged.Sum(row => row.Count);

            return merged
                .Select((row, index) => new VisitorBreakdownItem
                {
                    Label = row.Label,
                    Count = row.Count,
                    Percentage = total == 0 ? 0 : row.Count * 100d / total,
                    Color = Palette[index % Palette.Length]
                })
                .ToList();
        }

        private static List<VisitorPageItem> BuildPages(
            IEnumerable<(string? Path, int Count)> rows,
            int take,
            int totalVisits)
        {
            var merged = rows
                .Select(row => new
                {
                    Path = string.IsNullOrWhiteSpace(row.Path) ? "/" : row.Path!,
                    row.Count
                })
                .GroupBy(row => row.Path, StringComparer.OrdinalIgnoreCase)
                .Select(group => new { Path = group.Key, Count = group.Sum(row => row.Count) })
                .OrderByDescending(row => row.Count)
                .Take(take)
                .ToList();

            return merged
                .Select(row => new VisitorPageItem
                {
                    Path = row.Path,
                    Count = row.Count,
                    Percentage = totalVisits == 0 ? 0 : row.Count * 100d / totalVisits
                })
                .ToList();
        }
    }
}
