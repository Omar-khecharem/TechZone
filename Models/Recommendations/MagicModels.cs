using TechZone.Models;

namespace TechZone.Models.Recommendations;

public sealed class MagicRequest
{
    public string Need { get; init; } = string.Empty;

    public decimal? Budget { get; init; }
}

public sealed class NeedProfile
{
    public string OriginalNeed { get; init; } = string.Empty;

    public string NormalizedNeed { get; init; } = string.Empty;

    public IReadOnlyList<string> Keywords { get; init; } = Array.Empty<string>();

    public int? CategoryId { get; init; }

    public string? CategoryName { get; init; }

    public decimal? Budget { get; init; }
}

public sealed class ProductCandidate
{
    public required Product Product { get; init; }

    public int Score { get; init; }

    public bool CategoryMatch { get; init; }

    public int KeywordMatches { get; init; }
}

public enum RecommendationMode
{
    None,
    Ai,
    Fallback
}

public sealed class RecommendationItem
{
    public int ProductId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string ImageUrl { get; init; } = string.Empty;

    public string CategoryName { get; init; } = string.Empty;

    public decimal Price { get; init; }

    public int Stock { get; init; }

    public string Justification { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;
}

public sealed class RecommendationResult
{
    public RecommendationMode Mode { get; init; }

    public bool HasRecommendations => Products.Count > 0;

    public string Summary { get; init; } = string.Empty;

    public string GlobalExplanation { get; init; } = string.Empty;

    public string? Notice { get; init; }

    public decimal? Budget { get; init; }

    public decimal Total { get; init; }

    public decimal? Remaining { get; init; }

    public bool ExceedsBudget { get; init; }

    public IReadOnlyList<RecommendationItem> Products { get; init; } = Array.Empty<RecommendationItem>();
}

public sealed class MagicSelectionGuidance
{
    public string? RequestedChange { get; init; }

    public int? MaxRecommendations { get; init; }

    public IReadOnlyList<int> ExcludedProductIds { get; init; } = Array.Empty<int>();
}

public enum MagicAdjustmentKind
{
    Cheaper,
    MorePowerful,
    ReplaceProduct,
    ChangeCategory,
    NewBudget,
    FewerProducts
}

public sealed class MagicAdjustment
{
    public MagicAdjustmentKind Kind { get; init; }

    public int? ProductId { get; init; }

    public decimal? NewBudget { get; init; }

    public int? CategoryId { get; init; }
}

public sealed class MagicAdjustmentContext
{
    public required MagicRequest OriginalRequest { get; init; }

    public decimal? CurrentBudget { get; init; }

    public int? CurrentCategoryId { get; init; }

    public string? CurrentCategoryName { get; init; }

    public IReadOnlyList<RecommendationItem> CurrentProducts { get; init; } =
        Array.Empty<RecommendationItem>();
}

public sealed class MagicSelectionChanges
{
    public string AdjustmentLabel { get; init; } = string.Empty;

    public IReadOnlyList<RecommendationItem> KeptProducts { get; init; } =
        Array.Empty<RecommendationItem>();

    public IReadOnlyList<RecommendationItem> ReplacedProducts { get; init; } =
        Array.Empty<RecommendationItem>();

    public IReadOnlyList<RecommendationItem> RemovedProducts { get; init; } =
        Array.Empty<RecommendationItem>();

    public IReadOnlyList<RecommendationItem> AddedProducts { get; init; } =
        Array.Empty<RecommendationItem>();

    public decimal PreviousTotal { get; init; }

    public decimal NewTotal { get; init; }

    public decimal PriceDifference => NewTotal - PreviousTotal;

    public bool HasChanges =>
        KeptProducts.Count > 0 ||
        ReplacedProducts.Count > 0 ||
        RemovedProducts.Count > 0 ||
        AddedProducts.Count > 0 ||
        PriceDifference != 0m;
}

public sealed class MagicAdjustmentResult
{
    public bool Success { get; init; }

    public string? ErrorMessage { get; init; }

    public RecommendationResult? Result { get; init; }

    public MagicSelectionChanges? Changes { get; init; }

    public decimal? AppliedBudget { get; init; }

    public int? AppliedCategoryId { get; init; }

    public string? AppliedCategoryName { get; init; }

    public static MagicAdjustmentResult Failed(string message)
    {
        return new MagicAdjustmentResult
        {
            Success = false,
            ErrorMessage = message
        };
    }

    public static MagicAdjustmentResult Succeeded(
        RecommendationResult result,
        MagicSelectionChanges changes,
        decimal? appliedBudget = null,
        int? appliedCategoryId = null,
        string? appliedCategoryName = null)
    {
        return new MagicAdjustmentResult
        {
            Success = true,
            Result = result,
            Changes = changes,
            AppliedBudget = appliedBudget,
            AppliedCategoryId = appliedCategoryId,
            AppliedCategoryName = appliedCategoryName
        };
    }
}

public sealed class MagicSessionContext
{
    public MagicRequest OriginalRequest { get; set; } = new();

    public decimal? CurrentBudget { get; set; }

    public int? CurrentCategoryId { get; set; }

    public string? CurrentCategoryName { get; set; }

    public RecommendationResult CurrentResult { get; set; } = new();

    public MagicSelectionChanges? LastChanges { get; set; }

    public string? OwnerUserId { get; set; }

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
