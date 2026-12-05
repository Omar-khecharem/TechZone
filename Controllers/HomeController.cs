using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechZone.Interfaces;
using TechZone.Models;
using TechZone.ViewModels;

namespace TechZone.Controllers
{
    public class HomeController : Controller
    {
        private readonly IProductService _productService;
        private readonly IHomeMediaService _homeMediaService;

        public HomeController(IProductService productService, IHomeMediaService homeMediaService)
        {
            _productService = productService;
            _homeMediaService = homeMediaService;
        }

        public async Task<IActionResult> Index()
        {
            var products = await _productService.GetProductsAsync(
                searchTerm: null,
                categoryId: null,
                minPrice: null,
                maxPrice: null,
                inStockOnly: false,
                sort: "featured",
                page: 1,
                pageSize: 12);
            var categories = await _productService.GetCategoriesAsync();
            var homeMedia = await _homeMediaService.GetAsync();
            var categoryViewModels = categories
                .Select(category => new CategoryFilterViewModel
                {
                    Id = category.Id,
                    Name = category.Name,
                    Description = category.Description,
                    ImageUrl = category.ImageUrl
                })
                .ToList();

            ViewData["TechZoneCategories"] = categoryViewModels;

            var featuredProducts = products.Items
                .Select(MapProduct)
                .ToList();

            var heroProduct = await ResolveConfiguredProductAsync(homeMedia.HeroProductId)
                ?? featuredProducts.FirstOrDefault();

            var dealProduct = await ResolveConfiguredProductAsync(homeMedia.DealProductId)
                ?? featuredProducts.Skip(1).FirstOrDefault()
                ?? heroProduct;

            return View(new HomeViewModel
            {
                FeaturedProducts = featuredProducts,
                Categories = categoryViewModels,
                HeroProduct = heroProduct,
                DealProduct = dealProduct,
                DealTitle = homeMedia.DealTitle,
                DealText = homeMedia.DealText,
                DealDiscountPercent = homeMedia.DealDiscountPercent,
                DealEndsAt = homeMedia.DealEndsAt,
                HeroVideoUrl = homeMedia.HeroVideoUrl,
                HeroPosterUrl = homeMedia.HeroPosterUrl,
                PromoImageUrl = homeMedia.PromoImageUrl
            });
        }

        private async Task<ProductCardViewModel?> ResolveConfiguredProductAsync(int? productId)
        {
            if (productId is not int id)
            {
                return null;
            }

            var product = await _productService.GetProductByIdAsync(id);

            return product is null ? null : MapProduct(product);
        }

        private static ProductCardViewModel MapProduct(Product product) => new()
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            ImageUrl = product.ImageUrl,
            CategoryId = product.CategoryId,
            CategoryName = product.Category?.Name ?? string.Empty,
            Stock = product.Stock,
            SalesCount = product.SalesCount
        };

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Cookies()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
