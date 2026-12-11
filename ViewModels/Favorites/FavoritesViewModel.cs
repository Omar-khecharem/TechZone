namespace TechZone.ViewModels.Favorites
{
    public class FavoritesViewModel
    {
        public IReadOnlyList<ProductCardViewModel> Items { get; set; } =
            Array.Empty<ProductCardViewModel>();

        public int TotalCount => Items.Count;

        public bool IsEmpty => Items.Count == 0;
    }
}
