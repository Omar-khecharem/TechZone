using Microsoft.EntityFrameworkCore;
using System.Net.Mail;
using TechZone.Data;
using TechZone.Interfaces;
using TechZone.Models;

namespace TechZone.Services
{
    public class NewsletterService : INewsletterService
    {
        private readonly ApplicationDbContext _dbContext;

        public NewsletterService(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<NewsletterSubscriber> SubscribeAsync(
            string email,
            string? source,
            string? ipAddress,
            string? userAgent,
            CancellationToken cancellationToken = default)
        {
            var normalized = NormalizeEmail(email);

            if (!MailAddress.TryCreate(normalized, out _))
            {
                throw new ArgumentException("Adresse e-mail invalide.", nameof(email));
            }

            var subscriber = await _dbContext.NewsletterSubscribers
                .FirstOrDefaultAsync(item => item.Email == normalized, cancellationToken);

            if (subscriber is null)
            {
                subscriber = new NewsletterSubscriber
                {
                    Email = normalized,
                    Source = Truncate(source, 100),
                    IpAddress = Truncate(ipAddress, 64),
                    UserAgent = Truncate(userAgent, 512),
                    CreatedAt = DateTime.UtcNow
                };

                _dbContext.NewsletterSubscribers.Add(subscriber);
            }
            else
            {
                subscriber.IsActive = true;
                subscriber.Source = Truncate(source, 100) ?? subscriber.Source;
                subscriber.IpAddress = Truncate(ipAddress, 64) ?? subscriber.IpAddress;
                subscriber.UserAgent = Truncate(userAgent, 512) ?? subscriber.UserAgent;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            return subscriber;
        }

        public async Task<PagedResult<NewsletterSubscriber>> GetSubscribersAsync(
            string? search,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var query = _dbContext.NewsletterSubscribers.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(item =>
                    item.Email.Contains(term) ||
                    (item.Source != null && item.Source.Contains(term)));
            }

            var total = await query.CountAsync(cancellationToken);
            var safePageSize = pageSize <= 0 ? 20 : pageSize;
            var safePage = page < 1 ? 1 : page;

            var items = await query
                .OrderByDescending(item => item.CreatedAt)
                .Skip((safePage - 1) * safePageSize)
                .Take(safePageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<NewsletterSubscriber>
            {
                Items = items,
                Page = safePage,
                PageSize = safePageSize,
                TotalCount = total
            };
        }

        public Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default) =>
            _dbContext.NewsletterSubscribers.CountAsync(cancellationToken);

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var subscriber = await _dbContext.NewsletterSubscribers
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

            if (subscriber is null)
            {
                return false;
            }

            _dbContext.NewsletterSubscribers.Remove(subscriber);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return true;
        }

        private static string NormalizeEmail(string email) =>
            (email ?? string.Empty).Trim().ToLowerInvariant();

        private static string? Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var trimmed = value.Trim();

            return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
        }
    }
}
