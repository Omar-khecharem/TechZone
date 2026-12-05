using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using TechZone.Interfaces;
using TechZone.Models.Recommendations;
using TechZone.ViewModels;

namespace TechZone.Controllers
{
    public class TechZoneMagicController : Controller
    {
        private readonly ITechZoneMagicService _techZoneMagicService;
        private readonly IProductService _productService;
        private readonly IMagicSessionContextStore _contextStore;
        private readonly ILogger<TechZoneMagicController> _logger;

        public TechZoneMagicController(
            ITechZoneMagicService techZoneMagicService,
            IProductService productService,
            IMagicSessionContextStore contextStore,
            ILogger<TechZoneMagicController> logger)
        {
            _techZoneMagicService = techZoneMagicService;
            _productService = productService;
            _contextStore = contextStore;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var context = _contextStore.Get();
            var model = new TechZoneMagicViewModel();

            if (context is not null)
            {
                model.Need = context.OriginalRequest.Need;
                model.Budget = FormatBudget(
                    context.CurrentBudget ?? context.OriginalRequest.Budget);
                model.HasSearched = true;
                model.Result = MapResult(context.CurrentResult, context.LastChanges);

                if (model.Result.HasItems)
                {
                    model.Categories = await GetCategoryOptionsAsync(cancellationToken);
                }
            }

            if (TempData["ErrorMessage"] is string errorMessage &&
                !string.IsNullOrWhiteSpace(errorMessage))
            {
                ModelState.AddModelError(string.Empty, errorMessage);
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            TechZoneMagicViewModel model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (!TryParseOptionalBudget(model.Budget, out var budget))
            {
                ModelState.AddModelError(
                    nameof(model.Budget),
                    "Le budget estimatif doit être un nombre compris entre 1 et 1 000 000 DT, ou rester vide.");

                return View(model);
            }

            try
            {
                var result = await _techZoneMagicService.RecommendAsync(
                    new MagicRequest
                    {
                        Need = model.Need.Trim(),
                        Budget = budget
                    },
                    cancellationToken);

                _contextStore.Set(new MagicSessionContext
                {
                    OriginalRequest = new MagicRequest
                    {
                        Need = model.Need.Trim(),
                        Budget = budget
                    },
                    CurrentBudget = budget,
                    CurrentResult = result
                });

                return RedirectToAction(nameof(Index), "TechZoneMagic", new { }, "resultats");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "TechZoneMagic: une erreur serveur est survenue pendant la génération.");

                TempData["ErrorMessage"] =
                    "Une erreur est survenue pendant la génération. Réessayez dans quelques instants.";

                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Adjust(
            TechZoneMagicAdjustmentViewModel model,
            CancellationToken cancellationToken)
        {
            var context = _contextStore.Get();

            if (context is null || !context.CurrentResult.HasRecommendations)
            {
                TempData["ErrorMessage"] =
                    "Votre sélection a expiré. Relancez une recherche pour obtenir une nouvelle recommandation.";

                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid || model.Kind is not MagicAdjustmentKind kind)
            {
                TempData["ErrorMessage"] =
                    "L'ajustement demandé est invalide. Réessayez.";

                return RedirectToAction(nameof(Index));
            }

            decimal? newBudget = null;

            if (kind == MagicAdjustmentKind.NewBudget)
            {
                if (!TryParseBudget(model.NewBudget, out var parsedBudget))
                {
                    TempData["ErrorMessage"] =
                        "Le nouveau budget doit être un nombre compris entre 1 et 1 000 000 DT.";

                    return RedirectToAction(nameof(Index));
                }

                newBudget = parsedBudget;
            }

            if (kind == MagicAdjustmentKind.ReplaceProduct &&
                model.ProductId is not int)
            {
                TempData["ErrorMessage"] =
                    "Le produit à remplacer n'est pas précisé.";

                return RedirectToAction(nameof(Index));
            }

            if (kind == MagicAdjustmentKind.ChangeCategory &&
                model.CategoryId is not int)
            {
                TempData["ErrorMessage"] =
                    "La catégorie demandée n'est pas précisée.";

                return RedirectToAction(nameof(Index));
            }

            if (kind == MagicAdjustmentKind.FewerProducts &&
                context.CurrentResult.Products.Count <= 1)
            {
                TempData["ErrorMessage"] =
                    "La sélection contient déjà un seul produit.";

                return RedirectToAction(nameof(Index));
            }

            try
            {
                var outcome = await _techZoneMagicService.AdjustAsync(
                    new MagicAdjustmentContext
                    {
                        OriginalRequest = context.OriginalRequest,
                        CurrentBudget = context.CurrentBudget,
                        CurrentCategoryId = context.CurrentCategoryId,
                        CurrentCategoryName = context.CurrentCategoryName,
                        CurrentProducts = context.CurrentResult.Products
                    },
                    new MagicAdjustment
                    {
                        Kind = kind,
                        ProductId = model.ProductId,
                        NewBudget = newBudget,
                        CategoryId = model.CategoryId
                    },
                    cancellationToken);

                if (!outcome.Success ||
                    outcome.Result is null ||
                    outcome.Changes is null)
                {
                    TempData["ErrorMessage"] =
                        outcome.ErrorMessage ??
                        "L'ajustement n'a pas pu être appliqué.";

                    return RedirectToAction(nameof(Index));
                }

                context.CurrentResult = outcome.Result;
                context.LastChanges = outcome.Changes;

                if (outcome.AppliedBudget.HasValue)
                {
                    context.CurrentBudget = outcome.AppliedBudget;
                }

                if (outcome.AppliedCategoryId.HasValue)
                {
                    context.CurrentCategoryId = outcome.AppliedCategoryId;
                    context.CurrentCategoryName = outcome.AppliedCategoryName;
                }

                context.UpdatedAt = DateTimeOffset.UtcNow;
                _contextStore.Set(context);

                return RedirectToAction(nameof(Index), "TechZoneMagic", new { }, "resultats");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "TechZoneMagic: une erreur serveur est survenue pendant l'ajustement.");

                TempData["ErrorMessage"] =
                    "Une erreur est survenue pendant l'ajustement. Réessayez dans quelques instants.";

                return RedirectToAction(nameof(Index));
            }
        }

        private async Task<IReadOnlyList<TechZoneMagicCategoryViewModel>> GetCategoryOptionsAsync(
            CancellationToken cancellationToken)
        {
            try
            {
                var categories = await _productService.GetCategoriesAsync();
                cancellationToken.ThrowIfCancellationRequested();

                return categories
                    .OrderBy(category => category.Name, StringComparer.CurrentCultureIgnoreCase)
                    .Select(category => new TechZoneMagicCategoryViewModel
                    {
                        Id = category.Id,
                        Name = category.Name
                    })
                    .ToArray();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    "TechZoneMagic: les catégories sont indisponibles pour l'affichage ({ExceptionType}).",
                    exception.GetType().Name);

                return Array.Empty<TechZoneMagicCategoryViewModel>();
            }
        }

        private static TechZoneMagicResultViewModel MapResult(
            RecommendationResult result,
            MagicSelectionChanges? changes)
        {
            return new TechZoneMagicResultViewModel
            {
                Mode = result.Mode,
                Summary = result.Summary,
                GlobalExplanation = result.GlobalExplanation,
                Notice = result.Notice,
                Budget = result.Budget,
                Total = result.Total,
                Remaining = result.Remaining,
                ExceedsBudget = result.ExceedsBudget,
                Items = result.Products
                    .Select(MapItem)
                    .ToArray(),
                Changes = MapChanges(changes)
            };
        }

        private static TechZoneMagicChangesViewModel? MapChanges(
            MagicSelectionChanges? changes)
        {
            if (changes is null)
            {
                return null;
            }

            return new TechZoneMagicChangesViewModel
            {
                AdjustmentLabel = changes.AdjustmentLabel,
                KeptProducts = changes.KeptProducts
                    .Select(MapItem)
                    .ToArray(),
                ReplacedProducts = changes.ReplacedProducts
                    .Select(MapItem)
                    .ToArray(),
                RemovedProducts = changes.RemovedProducts
                    .Select(MapItem)
                    .ToArray(),
                AddedProducts = changes.AddedProducts
                    .Select(MapItem)
                    .ToArray(),
                PreviousTotal = changes.PreviousTotal,
                NewTotal = changes.NewTotal,
                PriceDifference = changes.PriceDifference
            };
        }

        private static TechZoneMagicItemViewModel MapItem(RecommendationItem product)
        {
            return new TechZoneMagicItemViewModel
            {
                ProductId = product.ProductId,
                Name = product.Name,
                Description = product.Description,
                ImageUrl = product.ImageUrl,
                CategoryName = product.CategoryName,
                Price = product.Price,
                Stock = product.Stock,
                Justification = product.Justification,
                Role = product.Role
            };
        }

        private static string? FormatBudget(decimal? budget)
        {
            return budget?.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static bool TryParseBudget(string? rawBudget, out decimal budget)
        {
            budget = 0m;

            if (string.IsNullOrWhiteSpace(rawBudget))
            {
                return false;
            }

            var normalized = rawBudget
                .Trim()
                .Replace(" ", string.Empty)
                .Replace("\u00A0", string.Empty)
                .Replace(',', '.');

            if (!decimal.TryParse(
                    normalized,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var parsedBudget))
            {
                return false;
            }

            parsedBudget = decimal.Round(parsedBudget, 2, MidpointRounding.AwayFromZero);

            if (parsedBudget is < 1m or > 1000000m)
            {
                return false;
            }

            budget = parsedBudget;
            return true;
        }

        private static bool TryParseOptionalBudget(string? rawBudget, out decimal? budget)
        {
            budget = null;

            if (string.IsNullOrWhiteSpace(rawBudget))
            {
                return true;
            }

            if (!TryParseBudget(rawBudget, out var parsedBudget))
            {
                return false;
            }

            budget = parsedBudget;
            return true;
        }
    }
}
