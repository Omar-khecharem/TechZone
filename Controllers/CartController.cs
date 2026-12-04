using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechZone.Interfaces;
using TechZone.Models;
using TechZone.ViewModels;

namespace TechZone.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private const int MaxBatchProducts = 5;

        private readonly ICartService _cartService;
        private readonly IProductService _productService;

        public CartController(ICartService cartService, IProductService productService)
        {
            _cartService = cartService;
            _productService = productService;
        }

        public async Task<IActionResult> Index()
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Challenge();
            }

            var cart = await _cartService.GetCartAsync(userId);

            return View(CartViewModel.FromCart(cart));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, string? returnUrl = null)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Challenge();
            }

            var result = await _cartService.AddAsync(userId, productId, 1);

            if (result != AddToCartStatus.Added)
            {
                TempData["ErrorMessage"] = GetAddMessage(result);
            }

            if (result == AddToCartStatus.ProductNotFound)
            {
                return RedirectToAction("Index", "Product");
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Details", "Product", new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSelection(List<int>? productIds)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Challenge();
            }

            var selectedIds = (productIds ?? new List<int>())
                .Where(productId => productId > 0)
                .Distinct()
                .Take(MaxBatchProducts)
                .ToArray();

            if (selectedIds.Length == 0)
            {
                const string message = "Sélectionnez au moins un produit à ajouter au panier.";

                if (IsAjaxRequest())
                {
                    return BadRequest(new { message });
                }

                TempData["ErrorMessage"] = message;
                return RedirectToAction(nameof(Index));
            }

            var items = new List<CartBatchAddItemResult>(selectedIds.Length);

            foreach (var productId in selectedIds)
            {
                var product = await _productService.GetProductByIdAsync(productId);
                var status = await _cartService.AddAsync(userId, productId, 1);

                items.Add(new CartBatchAddItemResult
                {
                    ProductId = productId,
                    ProductName = product?.Name ?? $"Produit #{productId}",
                    CurrentPrice = product?.Price,
                    Status = status,
                    Message = GetAddMessage(status)
                });
            }

            var cart = await _cartService.GetCartAsync(userId);
            var result = new CartBatchAddResult
            {
                Items = items,
                CartQuantity = cart?.Items.Sum(item => item.Quantity) ?? 0,
                CartUrl = Url.Action(nameof(Index), "Cart") ?? "/Cart"
            };

            if (IsAjaxRequest())
            {
                return Json(result);
            }

            TempData[result.AddedCount > 0 ? "SuccessMessage" : "ErrorMessage"] =
                BuildBatchMessage(result);

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Challenge();
            }

            var result = await _cartService.UpdateQuantityAsync(userId, cartItemId, quantity);

            TempData[result == CartOperationStatus.Success ? "SuccessMessage" : "ErrorMessage"] =
                GetUpdateMessage(result);

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int cartItemId)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Challenge();
            }

            var result = await _cartService.RemoveItemAsync(userId, cartItemId);

            TempData[result == CartOperationStatus.Success ? "SuccessMessage" : "ErrorMessage"] =
                GetRemoveMessage(result);

            return RedirectToAction(nameof(Index));
        }

        private bool TryGetCurrentUserId(out string userId)
        {
            userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            return userId.Length > 0;
        }

        private bool IsAjaxRequest()
        {
            return string.Equals(
                Request.Headers["X-Requested-With"],
                "XMLHttpRequest",
                StringComparison.OrdinalIgnoreCase);
        }

        private static string BuildBatchMessage(CartBatchAddResult result)
        {
            var failures = result.Items
                .Where(item => !item.Added)
                .Select(item => $"{item.ProductName} : {item.Message}")
                .ToArray();

            if (!result.HasFailures)
            {
                return $"{result.AddedCount} produit(s) ajouté(s) au panier.";
            }

            if (result.AddedCount == 0)
            {
                return $"Aucun produit n'a été ajouté. {string.Join(" ", failures)}";
            }

            return $"{result.AddedCount} produit(s) ajouté(s). Non ajouté(s) : {string.Join(" ", failures)}";
        }

        private static string GetAddMessage(AddToCartStatus status)
        {
            return status switch
            {
                AddToCartStatus.Added => "Le produit a été ajouté au panier.",
                AddToCartStatus.OutOfStock => "Ce produit est en rupture de stock.",
                AddToCartStatus.InsufficientStock => "La quantité demandée dépasse le stock disponible.",
                _ => "Le produit est introuvable."
            };
        }

        private static string GetUpdateMessage(CartOperationStatus status)
        {
            return status switch
            {
                CartOperationStatus.Success => "La quantité a été mise à jour.",
                CartOperationStatus.ItemNotFound => "Cet article n'existe pas dans votre panier.",
                CartOperationStatus.InvalidQuantity => "La quantité doit être supérieure à zéro.",
                CartOperationStatus.InsufficientStock => "La quantité demandée dépasse le stock disponible.",
                _ => "Impossible de mettre à jour la quantité."
            };
        }

        private static string GetRemoveMessage(CartOperationStatus status)
        {
            return status switch
            {
                CartOperationStatus.Success => "L'article a été supprimé du panier.",
                CartOperationStatus.ItemNotFound => "Cet article n'existe pas dans votre panier.",
                _ => "Impossible de supprimer cet article."
            };
        }
    }
}
