using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TechZone.Interfaces;
using TechZone.Models;
using TechZone.Models.Recommendations;
using TechZone.Options;

namespace TechZone.Services;

public sealed class ProductSelector : IProductSelector
{
    private readonly IProductService _productService;
    private readonly TechZoneMagicOptions _options;
    private readonly ILogger<ProductSelector> _logger;

    public ProductSelector(
        IProductService productService,
        IOptions<TechZoneMagicOptions> options,
        ILogger<ProductSelector> logger)
    {
        _productService = productService;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ProductCandidate>> SelectCandidatesAsync(
        NeedProfile profile,
        CancellationToken cancellationToken = default)
    {
        if (profile is null)
        {
            return Array.Empty<ProductCandidate>();
        }

        var maxCandidates = Math.Clamp(_options.MaxCandidates, 1, 100);
        var overrunPercent = Math.Clamp(_options.MaxBudgetOverrunPercent, 0m, 100m);
        var maxPrice = profile.Budget is > 0
            ? decimal.Round(
                profile.Budget.Value * (1m + (overrunPercent / 100m)),
                2,
                MidpointRounding.AwayFromZero)
            : (decimal?)null;

        var page = await _productService.GetProductsAsync(
            null,
            profile.CategoryId,
            null,
            maxPrice,
            true,
            "popular",
            1,
            maxCandidates);

        cancellationToken.ThrowIfCancellationRequested();

        var candidates = page.Items
            .Select(product => Score(product, profile))
            .OrderByDescending(candidate => candidate.Score)
            .ThenByDescending(candidate => candidate.Product.SalesCount)
            .ThenBy(candidate => candidate.Product.Price)
            .ThenBy(candidate => candidate.Product.Name, StringComparer.OrdinalIgnoreCase)
            .Take(maxCandidates)
            .ToArray();

        _logger.LogInformation(
            "TechZoneMagic: {CandidateCount} candidat(s) trouvé(s) pour la catégorie {CategoryName}.",
            candidates.Length,
            profile.CategoryName ?? "(toutes)");

        return candidates;
    }

    private static ProductCandidate Score(Product product, NeedProfile profile)
    {
        var score = 0;
        var categoryMatch = profile.CategoryId.HasValue &&
                            product.CategoryId == profile.CategoryId.Value;

        if (categoryMatch)
        {
            score += 100;
        }

        var normalizedName = TextNormalizer.Normalize(product.Name);
        var normalizedDescription = TextNormalizer.Normalize(product.Description);
        var keywordMatches = 0;

        foreach (var keyword in profile.Keywords)
        {
            if (TextNormalizer.ContainsPhrase(normalizedName, keyword))
            {
                keywordMatches++;
                score += 18;
            }
            else if (TextNormalizer.ContainsPhrase(normalizedDescription, keyword))
            {
                keywordMatches++;
                score += 8;
            }
        }

        if (product.Stock > 0)
        {
            score += 20;
        }

        if (profile.Budget is > 0)
        {
            if (product.Price <= profile.Budget.Value)
            {
                score += 20;
            }

            if (product.Price <= profile.Budget.Value * 0.75m)
            {
                score += 10;
            }
        }

        score += Math.Min(product.SalesCount, 100) / 5;

        if (product.Price <= 0)
        {
            score -= 25;
        }

        return new ProductCandidate
        {
            Product = product,
            Score = score,
            CategoryMatch = categoryMatch,
            KeywordMatches = keywordMatches
        };
    }
}
