using TechZone.Models.Newsletter;
using TechZone.Models.Shared;

namespace TechZone.ViewModels.Admin.Subscribers
{
    public class AdminSubscriberListViewModel
    {
        public string? Search { get; set; }

        public PagedResult<NewsletterSubscriber> Subscribers { get; set; } = new();

        public int TotalCount => Subscribers.TotalCount;
    }
}
