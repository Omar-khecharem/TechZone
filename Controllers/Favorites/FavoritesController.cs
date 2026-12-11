using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TechZone.Controllers.Favorites
{
    [Authorize]
    public class FavoritesController : Controller
    {
        private readonly IFavoriteService _favoriteService;

        public FavoritesController(IFavoriteService favoriteService)
        {
            _favoriteService = favoriteService;
        }

        public async Task<IActionResult> Index()
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Challenge();
            }

            var products = await _favoriteService.GetFavoritesAsync(userId);

            return View(new FavoritesViewModel
            {
                Items = products.Select(MapProduct).ToList()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int productId, string? returnUrl = null)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Challenge();
            }

            if (productId <= 0)
            {
                TempData["ErrorMessage"] = "Le produit est introuvable.";
                return RedirectToAction(nameof(Index));
            }

            var status = await _favoriteService.ToggleAsync(userId, productId);

            TempData[status == FavoriteOperationStatus.ProductNotFound ? "ErrorMessage" : "SuccessMessage"] =
                GetToggleMessage(status);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        private bool TryGetCurrentUserId(out string userId)
        {
            userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            return userId.Length > 0;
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
            SalesCount = product.SalesCount,
            IsFavorite = true
        };

        private static string GetToggleMessage(FavoriteOperationStatus status)
        {
            return status switch
            {
                FavoriteOperationStatus.Added => "Le produit a été ajouté à vos favoris.",
                FavoriteOperationStatus.Removed => "Le produit a été retiré de vos favoris.",
                _ => "Le produit est introuvable."
            };
        }
    }
}
