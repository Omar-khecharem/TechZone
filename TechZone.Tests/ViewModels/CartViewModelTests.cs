using TechZone.Models;
using TechZone.ViewModels;

namespace TechZone.Tests.ViewModels;

public sealed class CartViewModelTests
{
    [Fact]
    public void FromCart_UtiliseLePrixActuelDuProduitEtNonUnPrixPoste()
    {
        var cart = new Cart
        {
            UserId = "user-1",
            Items = new List<CartItem>
            {
                new()
                {
                    Id = 10,
                    ProductId = 1,
                    Quantity = 2,
                    Product = new Product
                    {
                        Id = 1,
                        Name = "Portable Etude",
                        Price = 1400m,
                        ImageUrl = "/images/products/1.webp",
                        Stock = 8
                    }
                }
            }
        };

        var viewModel = CartViewModel.FromCart(cart);

        var item = Assert.Single(viewModel.Items);
        Assert.Equal(1400m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(2800m, item.LineTotal);
        Assert.Equal(2800m, viewModel.Total);
    }
}
