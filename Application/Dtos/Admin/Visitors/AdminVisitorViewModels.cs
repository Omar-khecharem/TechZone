using TechZone.Domain.Shared;
using TechZone.Domain.Visitors;

namespace TechZone.Application.Dtos.Admin.Visitors
{
    public class AdminVisitorStats
    {
        public int TotalVisits { get; set; }

        public int UniqueVisitors { get; set; }

        public int TodayVisits { get; set; }

        public int CookieConsents { get; set; }

        public int AuthenticatedVisits { get; set; }

        public int AnonymousVisits { get; set; }

        public int ConnectedVisitors { get; set; }

        public DateTime? LastVisitAt { get; set; }

        public IReadOnlyList<VisitorTrendPoint> DailyVisits { get; set; } = Array.Empty<VisitorTrendPoint>();

        public IReadOnlyList<VisitorBreakdownItem> Devices { get; set; } = Array.Empty<VisitorBreakdownItem>();

        public IReadOnlyList<VisitorBreakdownItem> Browsers { get; set; } = Array.Empty<VisitorBreakdownItem>();

        public IReadOnlyList<VisitorBreakdownItem> Countries { get; set; } = Array.Empty<VisitorBreakdownItem>();

        public IReadOnlyList<VisitorPageItem> TopPages { get; set; } = Array.Empty<VisitorPageItem>();
    }

    public class VisitorTrendPoint
    {
        public string Label { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        public int Count { get; set; }

        public bool IsCurrent { get; set; }
    }

    public class VisitorBreakdownItem
    {
        public string Label { get; set; } = string.Empty;

        public int Count { get; set; }

        public double Percentage { get; set; }

        public string Color { get; set; } = "#2563eb";
    }

    public class VisitorPageItem
    {
        public string Path { get; set; } = string.Empty;

        public int Count { get; set; }

        public double Percentage { get; set; }
    }

    public class AdminVisitorListViewModel
    {
        public string? Search { get; set; }

        public PagedResult<SiteVisit> Visitors { get; set; } = new();

        public AdminVisitorStats Stats { get; set; } = new();
    }
}
