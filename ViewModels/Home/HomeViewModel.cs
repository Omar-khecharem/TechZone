namespace TechZone.ViewModels.Home
{
    public class HomeViewModel
    {
        public IReadOnlyList<ProductCardViewModel> FeaturedProducts { get; set; } =
            Array.Empty<ProductCardViewModel>();

        public IReadOnlyList<CategoryFilterViewModel> Categories { get; set; } =
            Array.Empty<CategoryFilterViewModel>();

        public ProductCardViewModel? HeroProduct { get; set; }

        public ProductCardViewModel? DealProduct { get; set; }

        public string? DealTitle { get; set; }

        public string? DealText { get; set; }

        public int? DealDiscountPercent { get; set; }

        public DateTime? DealEndsAt { get; set; }

        public string? HeroVideoUrl { get; set; }

        public string? HeroPosterUrl { get; set; }

        public string? PromoImageUrl { get; set; }
    }
}
