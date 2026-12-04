using MicrosoftOptions = Microsoft.Extensions.Options.Options;
using TechZone.Models;
using TechZone.Models.Recommendations;
using TechZone.Options;
using TechZone.Services;
using TechZone.Tests.Support;

namespace TechZone.Tests.Services;

public sealed class ProductSelectorTests
{
    [Fact]
    public async Task SelectCandidatesAsync_AppliqueLesFiltresEtLeDepassementAutorise()
    {
        var productService = new FakeProductService();
        productService.Products.AddRange(new[]
        {
            CreateProduct(1, "Portable Etude", 1, 1500m, 5, 10, "Léger pour les études"),
            CreateProduct(2, "Portable Pro", 1, 2000m, 5, 100, "Puissant pour le travail"),
            CreateProduct(3, "Smartphone", 2, 500m, 5, 50, "Téléphone compact")
        });

        var selector = new ProductSelector(
            productService,
            MicrosoftOptions.Create(new TechZoneMagicOptions()),
            new RecordingLogger<ProductSelector>());

        var candidates = await selector.SelectCandidatesAsync(new NeedProfile
        {
            CategoryId = 1,
            CategoryName = "Ordinateurs portables",
            Budget = 1700m,
            Keywords = new[] { "etude" }
        });

        var candidate = Assert.Single(candidates);
        Assert.Equal(1, candidate.Product.Id);
        Assert.True(candidate.CategoryMatch);
        Assert.Equal(1, candidate.KeywordMatches);

        var query = Assert.Single(productService.Queries);
        Assert.Equal(1, query.CategoryId);
        Assert.Equal(1955m, query.MaxPrice);
        Assert.True(query.InStockOnly);
        Assert.Equal("popular", query.Sort);
        Assert.Equal(30, query.PageSize);
    }

    [Fact]
    public async Task SelectCandidatesAsync_ClasseLesMotsClesAvantLesAutresProduits()
    {
        var productService = new FakeProductService();
        productService.Products.AddRange(new[]
        {
            CreateProduct(1, "Portable Etude", 1, 1000m, 5, 1, "Léger et autonome"),
            CreateProduct(2, "Portable Pro", 1, 1000m, 5, 50, "Puissant pour le bureau")
        });

        var selector = new ProductSelector(
            productService,
            MicrosoftOptions.Create(new TechZoneMagicOptions()),
            new RecordingLogger<ProductSelector>());

        var candidates = await selector.SelectCandidatesAsync(new NeedProfile
        {
            CategoryId = 1,
            CategoryName = "Ordinateurs portables",
            Budget = 1200m,
            Keywords = new[] { "etude" }
        });

        Assert.Equal(new[] { 1, 2 }, candidates.Select(candidate => candidate.Product.Id));
        Assert.True(candidates[0].Score > candidates[1].Score);
    }

    private static Product CreateProduct(
        int id,
        string name,
        int categoryId,
        decimal price,
        int stock,
        int salesCount,
        string description)
    {
        var categoryName = categoryId switch
        {
            1 => "Ordinateurs portables",
            2 => "Smartphones",
            3 => "Accessoires",
            _ => "Écrans"
        };

        return new Product
        {
            Id = id,
            Name = name,
            Description = description,
            Price = price,
            Stock = stock,
            SalesCount = salesCount,
            CategoryId = categoryId,
            Category = new Category { Id = categoryId, Name = categoryName },
            ImageUrl = $"/images/products/{id}.webp"
        };
    }
}
