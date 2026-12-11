namespace TechZone.ViewModels.Products
{
    public class ProductCardViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public string ImageUrl { get; set; } = string.Empty;

        public int CategoryId { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public int Stock { get; set; }

        public int SalesCount { get; set; }

        public bool IsFavorite { get; set; }

        public bool IsInStock => Stock > 0;
    }
}
