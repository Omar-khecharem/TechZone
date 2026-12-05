using TechZone.Models;

namespace TechZone.ViewModels.Admin
{
    public class AdminSubscriberListViewModel
    {
        public string? Search { get; set; }

        public PagedResult<NewsletterSubscriber> Subscribers { get; set; } = new();

        public int TotalCount => Subscribers.TotalCount;
    }

    public class AdminVisitorStats
    {
        public int TotalVisits { get; set; }

        public int UniqueVisitors { get; set; }

        public int TodayVisits { get; set; }

        public int CookieConsents { get; set; }
    }

    public class AdminVisitorListViewModel
    {
        public string? Search { get; set; }

        public PagedResult<SiteVisit> Visitors { get; set; } = new();

        public AdminVisitorStats Stats { get; set; } = new();
    }
}
