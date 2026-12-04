using System.ComponentModel.DataAnnotations;
using TechZone.Models.Recommendations;

namespace TechZone.ViewModels
{
    public class TechZoneMagicViewModel
    {
        [Required(ErrorMessage = "Décrivez le besoin pour lequel vous cherchez des produits.")]
        [StringLength(500, ErrorMessage = "La description du besoin ne peut pas dépasser 500 caractères.")]
        [Display(Name = "Votre besoin")]
        public string Need { get; set; } = string.Empty;

        [Required(ErrorMessage = "Indiquez le budget disponible.")]
        [StringLength(20, ErrorMessage = "Le budget saisi est trop long.")]
        [Display(Name = "Budget (DT)")]
        public string? Budget { get; set; }

        public bool HasSearched { get; set; }

        public TechZoneMagicResultViewModel? Result { get; set; }

        public IReadOnlyList<TechZoneMagicCategoryViewModel> Categories { get; set; } =
            Array.Empty<TechZoneMagicCategoryViewModel>();

        public bool CanAdjust => Result is { HasItems: true };

        public bool CanReduce => Result?.Items.Count > 1;
    }

    public class TechZoneMagicResultViewModel
    {
        public RecommendationMode Mode { get; set; }

        public string Summary { get; set; } = string.Empty;

        public string GlobalExplanation { get; set; } = string.Empty;

        public string? Notice { get; set; }

        public decimal? Budget { get; set; }

        public decimal Total { get; set; }

        public decimal? Remaining { get; set; }

        public bool ExceedsBudget { get; set; }

        public IReadOnlyList<TechZoneMagicItemViewModel> Items { get; set; } =
            Array.Empty<TechZoneMagicItemViewModel>();

        public TechZoneMagicChangesViewModel? Changes { get; set; }

        public bool HasItems => Items.Count > 0;

        public bool IsFallback => Mode == RecommendationMode.Fallback;

        public bool IsAi => Mode == RecommendationMode.Ai;
    }

    public class TechZoneMagicItemViewModel
    {
        public int ProductId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string ImageUrl { get; set; } = string.Empty;

        public string CategoryName { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public int Stock { get; set; }

        public string Justification { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public bool IsInStock => Stock > 0;
    }

    public class TechZoneMagicChangesViewModel
    {
        public string AdjustmentLabel { get; set; } = string.Empty;

        public IReadOnlyList<TechZoneMagicItemViewModel> KeptProducts { get; set; } =
            Array.Empty<TechZoneMagicItemViewModel>();

        public IReadOnlyList<TechZoneMagicItemViewModel> ReplacedProducts { get; set; } =
            Array.Empty<TechZoneMagicItemViewModel>();

        public IReadOnlyList<TechZoneMagicItemViewModel> RemovedProducts { get; set; } =
            Array.Empty<TechZoneMagicItemViewModel>();

        public IReadOnlyList<TechZoneMagicItemViewModel> AddedProducts { get; set; } =
            Array.Empty<TechZoneMagicItemViewModel>();

        public decimal PreviousTotal { get; set; }

        public decimal NewTotal { get; set; }

        public decimal PriceDifference { get; set; }

        public bool HasKeptProducts => KeptProducts.Count > 0;

        public bool HasReplacedProducts => ReplacedProducts.Count > 0;

        public bool HasRemovedProducts => RemovedProducts.Count > 0;

        public bool HasAddedProducts => AddedProducts.Count > 0;
    }

    public class TechZoneMagicAdjustmentViewModel
    {
        [Required(ErrorMessage = "Le type d'ajustement est obligatoire.")]
        public MagicAdjustmentKind? Kind { get; set; }

        public int? ProductId { get; set; }

        [StringLength(20, ErrorMessage = "Le budget saisi est trop long.")]
        public string? NewBudget { get; set; }

        public int? CategoryId { get; set; }
    }

    public class TechZoneMagicCategoryViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
