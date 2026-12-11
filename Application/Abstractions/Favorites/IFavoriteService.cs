namespace TechZone.Application.Abstractions.Favorites
{
    public interface IFavoriteService
    {
        Task<IReadOnlyList<Product>> GetFavoritesAsync(string userId);

        Task<IReadOnlyCollection<int>> GetFavoriteProductIdsAsync(string userId);

        Task<bool> IsFavoriteAsync(string userId, int productId);

        Task<FavoriteOperationStatus> ToggleAsync(string userId, int productId);
    }
}
