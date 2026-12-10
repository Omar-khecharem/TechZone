namespace TechZone.Application.Abstractions.Newsletter
{
    public interface INewsletterService
    {
        Task<NewsletterSubscriber> SubscribeAsync(
            string email,
            string? source,
            string? ipAddress,
            string? userAgent,
            CancellationToken cancellationToken = default);

        Task<PagedResult<NewsletterSubscriber>> GetSubscribersAsync(
            string? search,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default);

        Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
