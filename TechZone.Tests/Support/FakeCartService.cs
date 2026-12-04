using TechZone.Interfaces;
using TechZone.Models;

namespace TechZone.Tests.Support;

internal sealed class FakeCartService : ICartService
{
    public Dictionary<int, AddToCartStatus> Statuses { get; } = new();

    public Dictionary<int, int> Quantities { get; } = new();

    public List<CartAddCall> AddCalls { get; } = new();

    public Task<Cart?> GetCartAsync(string userId)
    {
        var cart = new Cart
        {
            UserId = userId,
            Items = Quantities
                .Select(pair => new CartItem
                {
                    ProductId = pair.Key,
                    Quantity = pair.Value,
                    Product = new Product
                    {
                        Id = pair.Key,
                        Name = $"Produit {pair.Key}",
                        Price = 100m,
                        Stock = 10
                    }
                })
                .ToList()
        };

        return Task.FromResult<Cart?>(cart);
    }

    public Task<AddToCartStatus> AddAsync(string userId, int productId, int quantity)
    {
        AddCalls.Add(new CartAddCall(userId, productId, quantity));

        var status = Statuses.TryGetValue(productId, out var configuredStatus)
            ? configuredStatus
            : AddToCartStatus.Added;

        if (status == AddToCartStatus.Added)
        {
            Quantities[productId] = Quantities.GetValueOrDefault(productId) + quantity;
        }

        return Task.FromResult(status);
    }

    public Task<CartOperationStatus> UpdateQuantityAsync(
        string userId,
        int cartItemId,
        int quantity)
    {
        throw new NotSupportedException();
    }

    public Task<CartOperationStatus> RemoveItemAsync(string userId, int cartItemId)
    {
        throw new NotSupportedException();
    }
}

internal sealed record CartAddCall(string UserId, int ProductId, int Quantity);
