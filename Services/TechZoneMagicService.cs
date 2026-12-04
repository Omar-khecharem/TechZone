using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TechZone.Interfaces;
using TechZone.Models;
using TechZone.Models.Recommendations;
using TechZone.Options;

namespace TechZone.Services;

public sealed class TechZoneMagicService : ITechZoneMagicService
{
    private readonly INeedInterpreter _needInterpreter;
    private readonly IProductSelector _productSelector;
    private readonly IRecommendationAssembler _recommendationAssembler;
    private readonly IProductService _productService;
    private readonly TechZoneMagicOptions _options;
    private readonly ILogger<TechZoneMagicService> _logger;

    public TechZoneMagicService(
        INeedInterpreter needInterpreter,
        IProductSelector productSelector,
        IRecommendationAssembler recommendationAssembler,
        IProductService productService,
        IOptions<TechZoneMagicOptions> options,
        ILogger<TechZoneMagicService> logger)
    {
        _needInterpreter = needInterpreter;
        _productSelector = productSelector;
        _recommendationAssembler = recommendationAssembler;
        _productService = productService;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<RecommendationResult> RecommendAsync(
        MagicRequest request,
        CancellationToken cancellationToken = default)
    {
        var maxNeedLength = Math.Clamp(_options.MaxNeedLength, 1, 2000);

        if (request is null || string.IsNullOrWhiteSpace(request.Need))
        {
            return NoResult("Décrivez votre besoin pour obtenir une recommandation.", request?.Budget);
        }

        if (request.Need.Trim().Length > maxNeedLength)
        {
            return NoResult(
                $"Votre besoin dépasse la limite de {maxNeedLength} caractères.",
                request.Budget);
        }

        if (request.Budget is <= 0)
        {
            return NoResult("Le budget doit être supérieur à zéro.", request.Budget);
        }

        NeedProfile profile;
        IReadOnlyList<ProductCandidate> candidates;

        try
        {
            profile = await _needInterpreter.InterpretAsync(request, cancellationToken);
            candidates = await _productSelector.SelectCandidatesAsync(profile, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "TechZoneMagic: le catalogue est indisponible ({ExceptionType}).",
                exception.GetType().Name);

            return NoResult(
                "Le catalogue est momentanément indisponible. Réessayez dans quelques instants.",
                request.Budget);
        }

        if (profile is null || candidates is null || candidates.Count == 0)
        {
            return NoResult(
                profile?.Budget is > 0
                    ? "Aucun produit disponible ne correspond à votre besoin dans ce budget."
                    : "Aucun produit disponible ne correspond à votre besoin.",
                profile?.Budget ?? request.Budget);
        }

        return await GenerateResultAsync(
            profile,
            candidates,
            CreateDefaultRules(),
            cancellationToken);
    }

    public async Task<MagicAdjustmentResult> AdjustAsync(
        MagicAdjustmentContext context,
        MagicAdjustment adjustment,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await AdjustCoreAsync(context, adjustment, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "TechZoneMagic: l'ajustement a échoué ({ExceptionType}).",
                exception.GetType().Name);

            return MagicAdjustmentResult.Failed(
                "L'ajustement n'a pas pu être appliqué. Réessayez dans quelques instants.");
        }
    }

    private async Task<MagicAdjustmentResult> AdjustCoreAsync(
        MagicAdjustmentContext context,
        MagicAdjustment adjustment,
        CancellationToken cancellationToken)
    {
        if (context is null ||
            adjustment is null ||
            string.IsNullOrWhiteSpace(context.OriginalRequest.Need) ||
            context.CurrentProducts.Count == 0)
        {
            return MagicAdjustmentResult.Failed(
                "La sélection précédente n'est plus disponible. Relancez une recherche.");
        }

        var maxNeedLength = Math.Clamp(_options.MaxNeedLength, 1, 2000);

        if (context.OriginalRequest.Need.Trim().Length > maxNeedLength)
        {
            return MagicAdjustmentResult.Failed(
                $"Le besoin initial dépasse la limite de {maxNeedLength} caractères.");
        }

        var previousTotal = context.CurrentProducts.Sum(product => product.Price);
        var previousCount = context.CurrentProducts.Count;
        var previousIds = context.CurrentProducts
            .Select(product => product.ProductId)
            .ToHashSet();
        var baseBudget = context.CurrentBudget ?? context.OriginalRequest.Budget;

        if (baseBudget is <= 0)
        {
            return MagicAdjustmentResult.Failed(
                "Le budget de la sélection n'est plus valide. Relancez une recherche.");
        }

        NeedProfile profile;

        try
        {
            profile = await _needInterpreter.InterpretAsync(
                new MagicRequest
                {
                    Need = context.OriginalRequest.Need,
                    Budget = baseBudget
                },
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "TechZoneMagic: le contexte de la sélection est indisponible ({ExceptionType}).",
                exception.GetType().Name);

            return MagicAdjustmentResult.Failed(
                "Le catalogue est momentanément indisponible. Réessayez dans quelques instants.");
        }

        var effectiveBudget = baseBudget ?? profile.Budget;

        profile = context.CurrentCategoryId is int currentCategoryId
            ? WithProfile(profile, effectiveBudget, currentCategoryId, context.CurrentCategoryName)
            : WithProfile(profile, effectiveBudget);

        var rules = CreateDefaultRules();
        var adjustmentLabel = string.Empty;
        decimal? appliedBudget = null;
        int? appliedCategoryId = null;
        string? appliedCategoryName = null;

        switch (adjustment.Kind)
        {
            case MagicAdjustmentKind.Cheaper:
                if (previousTotal <= 0m)
                {
                    return MagicAdjustmentResult.Failed(
                        "La sélection actuelle ne contient aucun prix exploitable.");
                }

                rules = rules with
                {
                    MaximumTotal = decimal.Round(
                        previousTotal - 0.01m,
                        2,
                        MidpointRounding.AwayFromZero),
                    RequestedChange =
                        $"Rends la sélection moins chère que la sélection actuelle, dont le total est de {FormatMoney(previousTotal)}."
                };
                adjustmentLabel = "Sélection moins chère";
                break;

            case MagicAdjustmentKind.MorePowerful:
                rules = rules with
                {
                    RequestedChange =
                        "Propose une sélection plus performante, en améliorant les produits les plus importants sans dépasser le budget."
                };
                adjustmentLabel = "Sélection plus performante";
                break;

            case MagicAdjustmentKind.ReplaceProduct:
                if (adjustment.ProductId is not int replaceProductId)
                {
                    return MagicAdjustmentResult.Failed(
                        "Le produit à remplacer n'est pas précisé.");
                }

                var replaceProduct = context.CurrentProducts
                    .FirstOrDefault(product => product.ProductId == replaceProductId);

                if (replaceProduct is null)
                {
                    return MagicAdjustmentResult.Failed(
                        "Le produit à remplacer ne fait pas partie de la sélection.");
                }

                rules = rules with
                {
                    RequestedChange =
                        $"Remplace le produit « {replaceProduct.Name} » par un autre produit pertinent.",
                    ExcludedProductIds = new[] { replaceProductId }
                };
                adjustmentLabel = $"Remplacement de « {replaceProduct.Name} »";
                break;

            case MagicAdjustmentKind.ChangeCategory:
                if (adjustment.CategoryId is not int categoryId)
                {
                    return MagicAdjustmentResult.Failed(
                        "La nouvelle catégorie n'est pas précisée.");
                }

                IReadOnlyList<Category> categories;

                try
                {
                    categories = await _productService.GetCategoriesAsync();
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    _logger.LogWarning(
                        "TechZoneMagic: les catégories sont indisponibles ({ExceptionType}).",
                        exception.GetType().Name);

                    return MagicAdjustmentResult.Failed(
                        "Les catégories sont momentanément indisponibles. Réessayez dans quelques instants.");
                }

                var category = categories.FirstOrDefault(item => item.Id == categoryId);

                if (category is null)
                {
                    return MagicAdjustmentResult.Failed(
                        "La catégorie demandée n'existe plus.");
                }

                profile = WithProfile(profile, effectiveBudget, category.Id, category.Name);
                rules = rules with
                {
                    RequestedChange =
                        $"Change la sélection vers la catégorie « {category.Name} » en respectant le budget."
                };
                adjustmentLabel = $"Nouvelle catégorie : {category.Name}";
                appliedCategoryId = category.Id;
                appliedCategoryName = category.Name;
                break;

            case MagicAdjustmentKind.NewBudget:
                if (adjustment.NewBudget is not decimal newBudget ||
                    newBudget is < 1m or > 1000000m)
                {
                    return MagicAdjustmentResult.Failed(
                        "Le nouveau budget doit être compris entre 1 et 1 000 000 DT.");
                }

                newBudget = decimal.Round(newBudget, 2, MidpointRounding.AwayFromZero);
                profile = WithProfile(profile, newBudget);
                rules = rules with
                {
                    MaximumTotal = newBudget,
                    RequestedChange =
                        $"Respecte un nouveau budget de {FormatMoney(newBudget)}."
                };
                adjustmentLabel = $"Nouveau budget : {FormatMoney(newBudget)}";
                appliedBudget = newBudget;
                break;

            case MagicAdjustmentKind.FewerProducts:
                if (previousCount <= 1)
                {
                    return MagicAdjustmentResult.Failed(
                        "La sélection contient déjà un seul produit.");
                }

                var targetCount = Math.Max(1, previousCount - 1);
                rules = rules with
                {
                    MaxRecommendations = targetCount,
                    RequestedChange =
                        $"Réduis la sélection à {targetCount} produit(s) maximum, en gardant les plus pertinents."
                };
                adjustmentLabel = $"Sélection réduite à {targetCount} produit(s)";
                break;

            default:
                return MagicAdjustmentResult.Failed(
                    "Le type d'ajustement demandé n'est pas reconnu.");
        }

        IReadOnlyList<ProductCandidate> candidates;

        try
        {
            candidates = await _productSelector.SelectCandidatesAsync(profile, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "TechZoneMagic: le catalogue est indisponible pendant l'ajustement ({ExceptionType}).",
                exception.GetType().Name);

            return MagicAdjustmentResult.Failed(
                "Le catalogue est momentanément indisponible. Réessayez dans quelques instants.");
        }

        if (candidates is null || candidates.Count == 0)
        {
            return MagicAdjustmentResult.Failed(
                "Aucun produit actualisé ne correspond à cet ajustement.");
        }

        var result = await GenerateResultAsync(
            profile,
            candidates,
            rules,
            cancellationToken);

        if (!result.HasRecommendations)
        {
            var failureMessage = adjustment.Kind switch
            {
                MagicAdjustmentKind.Cheaper =>
                    "Aucune sélection plus économique n'a pu être trouvée avec les produits disponibles.",
                MagicAdjustmentKind.MorePowerful =>
                    "Aucune sélection plus performante n'a pu être trouvée avec les produits disponibles.",
                MagicAdjustmentKind.ReplaceProduct =>
                    "Aucun produit de remplacement n'a pu être trouvé avec les produits disponibles.",
                MagicAdjustmentKind.ChangeCategory =>
                    "Aucun produit disponible ne correspond à la nouvelle catégorie.",
                MagicAdjustmentKind.NewBudget =>
                    "Aucun produit disponible ne correspond au nouveau budget.",
                MagicAdjustmentKind.FewerProducts =>
                    "La sélection n'a pas pu être réduite avec les produits disponibles.",
                _ => "Aucune sélection ajustée n'a pu être produite."
            };

            return MagicAdjustmentResult.Failed(failureMessage);
        }

        if (adjustment.Kind == MagicAdjustmentKind.Cheaper &&
            result.Total >= previousTotal)
        {
            return MagicAdjustmentResult.Failed(
                "Aucune sélection plus économique n'a pu être trouvée avec les produits disponibles.");
        }

        if (adjustment.Kind == MagicAdjustmentKind.FewerProducts &&
            result.Products.Count >= previousCount)
        {
            return MagicAdjustmentResult.Failed(
                "La sélection n'a pas pu être réduite avec les produits disponibles.");
        }

        if (adjustment.Kind == MagicAdjustmentKind.ReplaceProduct &&
            adjustment.ProductId is int replacedProductId)
        {
            if (result.Products.Any(product => product.ProductId == replacedProductId))
            {
                return MagicAdjustmentResult.Failed(
                    "Le produit demandé n'a pas pu être remplacé de façon fiable.");
            }

            if (!result.Products.Any(product => !previousIds.Contains(product.ProductId)))
            {
                return MagicAdjustmentResult.Failed(
                    "Aucun produit de remplacement n'a pu être trouvé.");
            }
        }

        var newIds = result.Products
            .Select(product => product.ProductId)
            .ToHashSet();
        var keptProducts = result.Products
            .Where(product => previousIds.Contains(product.ProductId))
            .ToArray();
        var removedProducts = context.CurrentProducts
            .Where(product => !newIds.Contains(product.ProductId))
            .ToArray();
        var addedProducts = result.Products
            .Where(product => !previousIds.Contains(product.ProductId))
            .ToArray();
        var replacedProducts = adjustment.Kind == MagicAdjustmentKind.ReplaceProduct &&
                               adjustment.ProductId is int selectedProductId
            ? removedProducts
                .Where(product => product.ProductId == selectedProductId)
                .ToArray()
            : Array.Empty<RecommendationItem>();
        var otherRemovedProducts = removedProducts
            .Where(product => replacedProducts.All(
                replaced => replaced.ProductId != product.ProductId))
            .ToArray();

        var changes = new MagicSelectionChanges
        {
            AdjustmentLabel = adjustmentLabel,
            KeptProducts = keptProducts,
            ReplacedProducts = replacedProducts,
            RemovedProducts = otherRemovedProducts,
            AddedProducts = addedProducts,
            PreviousTotal = previousTotal,
            NewTotal = result.Total
        };

        _logger.LogInformation(
            "TechZoneMagic: ajustement {AdjustmentKind} appliqué ({KeptCount} conservé(s), {AddedCount} ajouté(s)).",
            adjustment.Kind,
            keptProducts.Length,
            addedProducts.Length);

        return MagicAdjustmentResult.Succeeded(
            result,
            changes,
            appliedBudget,
            appliedCategoryId,
            appliedCategoryName);
    }

    private async Task<RecommendationResult> GenerateResultAsync(
        NeedProfile profile,
        IReadOnlyList<ProductCandidate> candidates,
        MagicGenerationRules rules,
        CancellationToken cancellationToken)
    {
        var excludedProductIds = rules.ExcludedProductIds.ToHashSet();
        var usableCandidates = candidates
            .Where(candidate => !excludedProductIds.Contains(candidate.Product.Id))
            .ToArray();

        if (usableCandidates.Length == 0)
        {
            return NoResult(
                "Aucun produit disponible ne correspond à cette demande.",
                profile.Budget);
        }

        var maxRecommendations = Math.Clamp(rules.MaxRecommendations, 1, 5);
        var guidance = new MagicSelectionGuidance
        {
            RequestedChange = rules.RequestedChange,
            MaxRecommendations = maxRecommendations,
            ExcludedProductIds = rules.ExcludedProductIds
        };

        AiSelectionResponse? selection = null;

        try
        {
            selection = await _recommendationAssembler.TrySelectAsync(
                profile,
                usableCandidates,
                cancellationToken,
                guidance);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                "TechZoneMagic: la sélection IA a échoué ({ExceptionType}).",
                exception.GetType().Name);
        }

        if (selection is not null)
        {
            try
            {
                var aiResult = await BuildAiResultAsync(
                    profile,
                    usableCandidates,
                    selection,
                    rules,
                    cancellationToken);

                if (aiResult is not null)
                {
                    _logger.LogInformation(
                        "TechZoneMagic: recommandation IA retournée avec {ProductCount} produit(s).",
                        aiResult.Products.Count);
                    return aiResult;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    "TechZoneMagic: la validation de la sélection IA a échoué ({ExceptionType}).",
                    exception.GetType().Name);
            }
        }

        try
        {
            var fallbackResult = await BuildFallbackAsync(
                profile,
                usableCandidates,
                rules,
                cancellationToken);

            if (fallbackResult is not null)
            {
                _logger.LogInformation(
                    "TechZoneMagic: sélection de secours retournée avec {ProductCount} produit(s).",
                    fallbackResult.Products.Count);
                return fallbackResult;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                "TechZoneMagic: la sélection de secours a échoué ({ExceptionType}).",
                exception.GetType().Name);
        }

        _logger.LogInformation("TechZoneMagic: aucune recommandation retournée.");

        return NoResult(
            profile.Budget is > 0
                ? "Aucun produit ne correspond à votre besoin dans le budget indiqué."
                : "Aucun produit ne correspond à votre besoin.",
            profile.Budget);
    }

    private async Task<RecommendationResult?> BuildAiResultAsync(
        NeedProfile profile,
        IReadOnlyList<ProductCandidate> candidates,
        AiSelectionResponse selection,
        MagicGenerationRules rules,
        CancellationToken cancellationToken)
    {
        if (selection.Produits is null || selection.Produits.Count == 0)
        {
            return null;
        }

        var maxRecommendations = Math.Clamp(rules.MaxRecommendations, 1, 5);
        var candidateById = candidates
            .GroupBy(candidate => candidate.Product.Id)
            .ToDictionary(group => group.Key, group => group.First());
        var seenProductIds = new HashSet<int>();
        var items = new List<RecommendationItem>();
        var budget = profile.Budget;
        var overrunPercent = Math.Clamp(_options.MaxBudgetOverrunPercent, 0m, 100m);
        var allowedTotal = rules.MaximumTotal is > 0
            ? GetMaximumTotal(budget, rules.MaximumTotal)
            : budget is > 0
                ? decimal.Round(
                    budget.Value * (1m + (overrunPercent / 100m)),
                    2,
                    MidpointRounding.AwayFromZero)
                : null;
        var runningTotal = 0m;

        foreach (var selected in selection.Produits.Take(maxRecommendations))
        {
            if (selected is null ||
                !candidateById.TryGetValue(selected.ProductId, out _) ||
                !seenProductIds.Add(selected.ProductId))
            {
                return null;
            }

            var product = await _productService.GetProductByIdAsync(selected.ProductId);
            cancellationToken.ThrowIfCancellationRequested();

            if (product is null || product.Stock <= 0)
            {
                return null;
            }

            if (allowedTotal.HasValue &&
                runningTotal + product.Price > allowedTotal.Value)
            {
                continue;
            }

            items.Add(MapItem(
                product,
                selected.Justification,
                selected.Role));
            runningTotal += product.Price;
        }

        if (items.Count == 0)
        {
            return null;
        }

        var total = runningTotal;
        var exceedsBudget = false;
        string? notice = null;

        if (budget is > 0 && total > budget.Value)
        {
            exceedsBudget = true;
            notice = $"Le total dépasse votre budget de {FormatMoney(total - budget.Value)}.";
        }

        return new RecommendationResult
        {
            Mode = RecommendationMode.Ai,
            Summary = BuildSummary(profile, selection.ResumeBesoin),
            GlobalExplanation = BuildGlobalExplanation(selection.ExplicationGlobale),
            Notice = notice,
            Budget = budget,
            Total = total,
            Remaining = budget.HasValue ? budget.Value - total : null,
            ExceedsBudget = exceedsBudget,
            Products = items
        };
    }

    private async Task<RecommendationResult?> BuildFallbackAsync(
        NeedProfile profile,
        IReadOnlyList<ProductCandidate> candidates,
        MagicGenerationRules rules,
        CancellationToken cancellationToken)
    {
        var maxRecommendations = Math.Clamp(rules.MaxRecommendations, 1, 5);
        var maxTotal = GetMaximumTotal(profile.Budget, rules.MaximumTotal);
        var orderedCandidates = candidates
            .Where(candidate => candidate.Product.Stock > 0)
            .OrderByDescending(candidate => candidate.Score)
            .ThenByDescending(candidate => candidate.Product.SalesCount)
            .ThenBy(candidate => candidate.Product.Price)
            .ThenBy(candidate => candidate.Product.Name, StringComparer.OrdinalIgnoreCase);

        var items = new List<RecommendationItem>();
        var seenProductIds = new HashSet<int>();
        var total = 0m;

        foreach (var candidate in orderedCandidates)
        {
            if (items.Count >= maxRecommendations)
            {
                break;
            }

            if (!seenProductIds.Add(candidate.Product.Id))
            {
                continue;
            }

            if (maxTotal is > 0 &&
                total + candidate.Product.Price > maxTotal.Value)
            {
                continue;
            }

            var product = await _productService.GetProductByIdAsync(candidate.Product.Id);
            cancellationToken.ThrowIfCancellationRequested();

            if (product is null || product.Stock <= 0)
            {
                continue;
            }

            if (maxTotal is > 0 &&
                total + product.Price > maxTotal.Value)
            {
                continue;
            }

            items.Add(MapItem(
                product,
                BuildFallbackJustification(profile, product),
                "Sélection de secours"));
            total += product.Price;
        }

        if (items.Count == 0)
        {
            return null;
        }

        return new RecommendationResult
        {
            Mode = RecommendationMode.Fallback,
            Summary = BuildSummary(profile, null),
            GlobalExplanation =
                "L'assistant IA n'a pas pu produire de recommandation fiable. Cette sélection de secours est calculée directement à partir du catalogue TechZone.",
            Notice =
                "Sélection de secours : elle ne provient pas de l'assistant IA et reste à vérifier avant achat.",
            Budget = profile.Budget,
            Total = total,
            Remaining = profile.Budget.HasValue ? profile.Budget.Value - total : null,
            ExceedsBudget = false,
            Products = items
        };
    }

    private RecommendationItem MapItem(
        Product product,
        string? justification,
        string? role)
    {
        return new RecommendationItem
        {
            ProductId = product.Id,
            Name = TextNormalizer.Truncate(product.Name, 200),
            Description = TextNormalizer.Truncate(
                TextNormalizer.StripControlCharacters(product.Description),
                _options.MaxDescriptionLength),
            ImageUrl = TextNormalizer.Truncate(product.ImageUrl, 500),
            CategoryName = TextNormalizer.Truncate(product.Category?.Name, 100),
            Price = product.Price,
            Stock = product.Stock,
            Justification = TextNormalizer.Truncate(
                TextNormalizer.StripControlCharacters(justification),
                Math.Clamp(_options.MaxJustificationLength, 1, 4000)),
            Role = TextNormalizer.Truncate(
                TextNormalizer.StripControlCharacters(role),
                80)
        };
    }

    private static NeedProfile WithProfile(
        NeedProfile profile,
        decimal? budget,
        int? categoryId = null,
        string? categoryName = null)
    {
        return new NeedProfile
        {
            OriginalNeed = profile.OriginalNeed,
            NormalizedNeed = profile.NormalizedNeed,
            Keywords = profile.Keywords,
            CategoryId = categoryId ?? profile.CategoryId,
            CategoryName = categoryName ?? profile.CategoryName,
            Budget = budget ?? profile.Budget
        };
    }

    private MagicGenerationRules CreateDefaultRules()
    {
        return new MagicGenerationRules
        {
            MaxRecommendations = Math.Clamp(_options.MaxRecommendations, 1, 5)
        };
    }

    private static decimal? GetMaximumTotal(decimal? budget, decimal? maximumTotal)
    {
        if (budget is > 0 && maximumTotal is > 0)
        {
            return Math.Min(budget.Value, maximumTotal.Value);
        }

        if (maximumTotal is > 0)
        {
            return maximumTotal;
        }

        return budget is > 0 ? budget : null;
    }

    private static string BuildSummary(NeedProfile profile, string? aiSummary)
    {
        var summary = TextNormalizer.Truncate(
            TextNormalizer.StripControlCharacters(aiSummary),
            500);

        return string.IsNullOrWhiteSpace(summary)
            ? TextNormalizer.Truncate(profile.OriginalNeed, 200)
            : summary;
    }

    private static string BuildGlobalExplanation(string? aiExplanation)
    {
        var explanation = TextNormalizer.Truncate(
            TextNormalizer.StripControlCharacters(aiExplanation),
            500);

        return string.IsNullOrWhiteSpace(explanation)
            ? "Voici une sélection cohérente avec votre besoin, votre budget et les produits disponibles."
            : explanation;
    }

    private static string BuildFallbackJustification(NeedProfile profile, Product product)
    {
        var category = product.Category?.Name;

        if (!string.IsNullOrWhiteSpace(category))
        {
            return $"Sélectionné dans la catégorie {category} pour répondre à votre besoin, avec un prix et un stock vérifiés.";
        }

        if (profile.Budget is > 0)
        {
            return "Sélectionné car son prix respecte votre budget et que le produit est disponible en stock.";
        }

        return "Sélectionné pour sa disponibilité et sa popularité dans le catalogue TechZone.";
    }

    private static RecommendationResult NoResult(string message, decimal? budget)
    {
        return new RecommendationResult
        {
            Mode = RecommendationMode.None,
            Summary = "Aucune recommandation",
            GlobalExplanation = message,
            Budget = budget,
            Total = 0m,
            Remaining = budget,
            ExceedsBudget = false,
            Products = Array.Empty<RecommendationItem>()
        };
    }

    private static string FormatMoney(decimal amount)
    {
        return $"{amount.ToString("0.00", CultureInfo.InvariantCulture)} TND";
    }

    private sealed record MagicGenerationRules
    {
        public int MaxRecommendations { get; init; } = 3;

        public decimal? MaximumTotal { get; init; }

        public string? RequestedChange { get; init; }

        public IReadOnlyList<int> ExcludedProductIds { get; init; } = Array.Empty<int>();
    }
}
