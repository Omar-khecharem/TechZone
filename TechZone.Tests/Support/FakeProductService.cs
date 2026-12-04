using TechZone.Interfaces;
using TechZone.Models;

namespace TechZone.Tests.Support;

internal sealed class FakeProductService : IProductService
{
    public List<Category> Categories { get; } = new();

    public List<Product> Products { get; } = new();

    public List<ProductQuery> Queries { get; } = new();

    public Task<PagedResult<Product>> GetProductsAsync(
        string? searchTerm,
        int? categoryId,
        decimal? minPrice,
        decimal? maxPrice,
        bool inStockOnly,
        string? sort,
        int page,
        int pageSize)
    {
        Queries.Add(new ProductQuery(
            searchTerm,
            categoryId,
            minPrice,
            maxPrice,
            inStockOnly,
            sort,
            page,
            pageSize));

        var query = Products.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(product => product.Name.Contains(
                searchTerm,
                StringComparison.OrdinalIgnoreCase));
        }

        if (categoryId is int selectedCategoryId)
        {
            query = query.Where(product => product.CategoryId == selectedCategoryId);
        }

        if (minPrice is decimal minimumPrice)
        {
            query = query.Where(product => product.Price >= minimumPrice);
        }

        if (maxPrice is decimal maximumPrice)
        {
            query = query.Where(product => product.Price <= maximumPrice);
        }

        if (inStockOnly)
        {
            query = query.Where(product => product.Stock > 0);
        }

        var orderedQuery = sort switch
        {
            "price_asc" => query.OrderBy(product => product.Price),
            "price_desc" => query.OrderByDescending(product => product.Price),
            "newest" => query.OrderByDescending(product => product.CreatedAt),
            _ => query.OrderByDescending(product => product.SalesCount)
        };

        var normalizedPage = Math.Max(page, 1);
        var normalizedPageSize = Math.Max(pageSize, 1);
        var totalCount = orderedQuery.Count();
        var items = orderedQuery
            .ThenBy(product => product.Id)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToArray();

        return Task.FromResult(new PagedResult<Product>
        {
            Items = items,
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            TotalCount = totalCount
        });
    }

    public Task<IReadOnlyList<Category>> GetCategoriesAsync()
    {
        return Task.FromResult<IReadOnlyList<Category>>(Categories);
    }

    public Task<IReadOnlyDictionary<int, int>> GetCategoryProductCountsAsync()
    {
        IReadOnlyDictionary<int, int> counts = Products
            .GroupBy(product => product.CategoryId)
            .ToDictionary(group => group.Key, group => group.Count());

        return Task.FromResult(counts);
    }

    public Task<(decimal MinPrice, decimal MaxPrice)> GetPriceRangeAsync()
    {
        return Task.FromResult(Products.Count == 0
            ? (0m, 0m)
            : (Products.Min(product => product.Price), Products.Max(product => product.Price)));
    }

    public Task<Product?> GetProductByIdAsync(int productId)
    {
        return Task.FromResult(Products.FirstOrDefault(product => product.Id == productId));
    }
}

internal sealed record ProductQuery(
    string? SearchTerm,
    int? CategoryId,
    decimal? MinPrice,
    decimal? MaxPrice,
    bool InStockOnly,
    string? Sort,
    int Page,
    int PageSize);
