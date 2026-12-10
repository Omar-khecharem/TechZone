namespace TechZone.Application.Abstractions.Cart
{
    public interface ICartService
    {
        Task<global::TechZone.Domain.Cart.Cart?> GetCartAsync(string userId);

        Task<AddToCartStatus> AddAsync(string userId, int productId, int quantity);

        Task<CartOperationStatus> UpdateQuantityAsync(string userId, int cartItemId, int quantity);

        Task<CartOperationStatus> RemoveItemAsync(string userId, int cartItemId);
    }
}
