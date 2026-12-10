using TechZone.Domain.Newsletter;
using TechZone.Domain.Shared;

namespace TechZone.Application.Dtos.Admin.Subscribers
{
    public class AdminSubscriberListViewModel
    {
        public string? Search { get; set; }

        public PagedResult<NewsletterSubscriber> Subscribers { get; set; } = new();

        public int TotalCount => Subscribers.TotalCount;
    }
}
