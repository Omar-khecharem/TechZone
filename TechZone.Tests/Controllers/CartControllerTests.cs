using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using TechZone.Controllers;
using TechZone.Models;
using TechZone.Tests.Support;

namespace TechZone.Tests.Controllers;

public sealed class CartControllerTests
{
    [Fact]
    public async Task AddSelection_AjouteUnProduitAvecLePrixActuelDeLaBase()
    {
        var productService = new FakeProductService();
        productService.Products.Add(CreateProduct(1, 1299.90m));

        var cartService = new FakeCartService();
        var controller = CreateController(cartService, productService);

        var outcome = await controller.AddSelection(new List<int> { 1 });

        var json = Assert.IsType<JsonResult>(outcome);
        var result = Assert.IsType<CartBatchAddResult>(json.Value);

        Assert.Equal(1, result.AddedCount);
        Assert.Equal(0, result.FailedCount);
        Assert.Equal(1, result.CartQuantity);

        var item = Assert.Single(result.Items);
        Assert.Equal(1, item.ProductId);
        Assert.Equal("Produit 1", item.ProductName);
        Assert.Equal(1299.90m, item.CurrentPrice);
        Assert.True(item.Added);

        var call = Assert.Single(cartService.AddCalls);
        Assert.Equal(1, call.ProductId);
        Assert.Equal(1, call.Quantity);
    }

    [Fact]
    public async Task AddSelection_AjoutePlusieursProduitsEtMetAJourLaQuantiteDuPanier()
    {
        var productService = new FakeProductService();
        productService.Products.AddRange(new[]
        {
            CreateProduct(1, 500m),
            CreateProduct(2, 700m)
        });

        var cartService = new FakeCartService();
        var controller = CreateController(cartService, productService);

        var outcome = await controller.AddSelection(new List<int> { 1, 2 });

        var json = Assert.IsType<JsonResult>(outcome);
        var result = Assert.IsType<CartBatchAddResult>(json.Value);

        Assert.Equal(2, result.AddedCount);
        Assert.Equal(0, result.FailedCount);
        Assert.Equal(2, result.CartQuantity);
        Assert.Equal(2, cartService.AddCalls.Count);
    }

    [Fact]
    public async Task AddSelection_GereLesEchecsPartielsEtDonneLeDetail()
    {
        var productService = new FakeProductService();
        productService.Products.AddRange(new[]
        {
            CreateProduct(1, 500m),
            CreateProduct(2, 700m)
        });

        var cartService = new FakeCartService();
        cartService.Statuses[2] = AddToCartStatus.InsufficientStock;
        cartService.Statuses[99] = AddToCartStatus.ProductNotFound;

        var controller = CreateController(cartService, productService);

        var outcome = await controller.AddSelection(new List<int> { 1, 2, 99 });

        var json = Assert.IsType<JsonResult>(outcome);
        var result = Assert.IsType<CartBatchAddResult>(json.Value);

        Assert.Equal(1, result.AddedCount);
        Assert.Equal(2, result.FailedCount);
        Assert.True(result.HasFailures);
        Assert.Equal(1, result.CartQuantity);

        var added = Assert.Single(result.Items, item => item.Added);
        Assert.Equal(1, added.ProductId);

        var stockFailure = Assert.Single(result.Items, item => item.ProductId == 2);
        Assert.Equal(AddToCartStatus.InsufficientStock, stockFailure.Status);
        Assert.Contains("stock", stockFailure.Message, StringComparison.OrdinalIgnoreCase);

        var missingProduct = Assert.Single(result.Items, item => item.ProductId == 99);
        Assert.Equal(AddToCartStatus.ProductNotFound, missingProduct.Status);
        Assert.Equal("Produit #99", missingProduct.ProductName);
        Assert.Contains("introuvable", missingProduct.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AddSelection_RefuseUnProduitSupprimeSansAjouterLesAutresEnDouble()
    {
        var productService = new FakeProductService();
        productService.Products.Add(CreateProduct(1, 500m));

        var cartService = new FakeCartService();
        cartService.Statuses[42] = AddToCartStatus.ProductNotFound;

        var controller = CreateController(cartService, productService);

        var outcome = await controller.AddSelection(new List<int> { 1, 1, 42 });

        var json = Assert.IsType<JsonResult>(outcome);
        var result = Assert.IsType<CartBatchAddResult>(json.Value);

        Assert.Equal(2, cartService.AddCalls.Count);
        Assert.Equal(1, result.AddedCount);
        Assert.Equal(1, result.FailedCount);
        Assert.Null(result.Items.Single(item => item.ProductId == 42).CurrentPrice);
    }

    [Fact]
    public async Task AddSelection_RefuseUneSelectionVide()
    {
        var controller = CreateController(new FakeCartService(), new FakeProductService());

        var outcome = await controller.AddSelection(new List<int>());

        var badRequest = Assert.IsType<BadRequestObjectResult>(outcome);
        Assert.NotNull(badRequest.Value);
    }

    private static CartController CreateController(
        FakeCartService cartService,
        FakeProductService productService,
        string userId = "user-1")
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, userId) },
                "Test"))
        };
        httpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";

        var controller = new CartController(cartService, productService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            },
            Url = new FakeUrlHelper()
        };

        return controller;
    }

    private static Product CreateProduct(int id, decimal price)
    {
        return new Product
        {
            Id = id,
            Name = $"Produit {id}",
            Description = "Une description",
            Price = price,
            Stock = 10,
            SalesCount = 0,
            CategoryId = 1,
            Category = new Category { Id = 1, Name = "Ordinateurs portables" },
            ImageUrl = $"/images/products/{id}.webp"
        };
    }

    private sealed class FakeUrlHelper : IUrlHelper
    {
        public ActionContext ActionContext { get; } = new();

        public string? Action(UrlActionContext actionContext)
        {
            return "/Cart";
        }

        public string? Content(string? contentPath)
        {
            return contentPath;
        }

        public string? RouteUrl(UrlRouteContext routeContext)
        {
            return "/Cart";
        }

        public string? Link(string? routeName, object? values)
        {
            return "/Cart";
        }

        public bool IsLocalUrl(string? url)
        {
            return !string.IsNullOrWhiteSpace(url) &&
                   url.StartsWith("/", StringComparison.Ordinal);
        }
    }
}

