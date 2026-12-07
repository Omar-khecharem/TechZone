namespace TechZone.Models.Cart
{
    public sealed class CartBatchAddResult
    {
        public IReadOnlyList<CartBatchAddItemResult> Items { get; init; } =
            Array.Empty<CartBatchAddItemResult>();

        public int CartQuantity { get; init; }

        public string CartUrl { get; init; } = "/Cart";

        public int AddedCount => Items.Count(item => item.Added);

        public int FailedCount => Items.Count(item => !item.Added);

        public bool HasFailures => FailedCount > 0;
    }

    public sealed class CartBatchAddItemResult
    {
        public int ProductId { get; init; }

        public string ProductName { get; init; } = string.Empty;

        public decimal? CurrentPrice { get; init; }

        public AddToCartStatus Status { get; init; }

        public string Message { get; init; } = string.Empty;

        public bool Added => Status == AddToCartStatus.Added;
    }
}
