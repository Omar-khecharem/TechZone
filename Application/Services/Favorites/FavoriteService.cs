using Microsoft.EntityFrameworkCore;
using TechZone.Infrastructure.Persistence;

namespace TechZone.Application.Services.Favorites
{
    public class FavoriteService : IFavoriteService
    {
        private readonly ApplicationDbContext _dbContext;

        public FavoriteService(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IReadOnlyList<Product>> GetFavoritesAsync(string userId)
        {
            return await _dbContext.Favorites
                .AsNoTracking()
                .Where(favorite => favorite.UserId == userId)
                .Include(favorite => favorite.Product)
                .ThenInclude(product => product.Category)
                .OrderByDescending(favorite => favorite.CreatedAt)
                .Select(favorite => favorite.Product)
                .ToListAsync();
        }

        public async Task<IReadOnlyCollection<int>> GetFavoriteProductIdsAsync(string userId)
        {
            return await _dbContext.Favorites
                .AsNoTracking()
                .Where(favorite => favorite.UserId == userId)
                .Select(favorite => favorite.ProductId)
                .ToListAsync();
        }

        public Task<bool> IsFavoriteAsync(string userId, int productId)
        {
            return _dbContext.Favorites
                .AsNoTracking()
                .AnyAsync(favorite => favorite.UserId == userId && favorite.ProductId == productId);
        }

        public async Task<FavoriteOperationStatus> ToggleAsync(string userId, int productId)
        {
            var productExists = await _dbContext.Products
                .AsNoTracking()
                .AnyAsync(product => product.Id == productId);

            if (!productExists)
            {
                return FavoriteOperationStatus.ProductNotFound;
            }

            var favorite = await _dbContext.Favorites
                .FirstOrDefaultAsync(item => item.UserId == userId && item.ProductId == productId);

            if (favorite is null)
            {
                _dbContext.Favorites.Add(new Favorite
                {
                    UserId = userId,
                    ProductId = productId
                });

                await _dbContext.SaveChangesAsync();
                return FavoriteOperationStatus.Added;
            }

            _dbContext.Favorites.Remove(favorite);
            await _dbContext.SaveChangesAsync();

            return FavoriteOperationStatus.Removed;
        }
    }
}
