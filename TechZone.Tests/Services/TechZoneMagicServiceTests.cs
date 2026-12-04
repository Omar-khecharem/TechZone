using MicrosoftOptions = Microsoft.Extensions.Options.Options;
using TechZone.Models;
using TechZone.Models.Recommendations;
using TechZone.Options;
using TechZone.Services;
using TechZone.Tests.Support;

namespace TechZone.Tests.Services;

public sealed class TechZoneMagicServiceTests
{
    [Fact]
    public async Task RecommendAsync_RetourneLaSelectionIaEtCalculeLeTotalCoteServeur()
    {
        var productService = new FakeProductService();
        var first = CreateProduct(1, 1200m);
        var second = CreateProduct(2, 700m);
        productService.Products.AddRange(new[] { first, second });

        var assembler = new StubRecommendationAssembler
        {
            Selection = CreateSelection(1, 2)
        };

        var service = CreateService(
            productService,
            assembler,
            CreateProfile(2000m),
            CreateCandidates(first, second));

        var result = await service.RecommendAsync(new MagicRequest
        {
            Need = "Un ordinateur portable pour les études",
            Budget = 2000m
        });

        Assert.Equal(RecommendationMode.Ai, result.Mode);
        Assert.Equal(1900m, result.Total);
        Assert.Equal(100m, result.Remaining);
        Assert.False(result.ExceedsBudget);
        Assert.Equal(new[] { 1, 2 }, result.Products.Select(product => product.ProductId));
    }

    [Fact]
    public async Task RecommendAsync_RefuseUnProduitInventeEtUtiliseLeSecours()
    {
        var productService = new FakeProductService();
        var first = CreateProduct(1, 500m);
        var second = CreateProduct(2, 400m);
        productService.Products.AddRange(new[] { first, second });

        var assembler = new StubRecommendationAssembler
        {
            Selection = CreateSelection(999)
        };

        var service = CreateService(
            productService,
            assembler,
            CreateProfile(1000m),
            CreateCandidates(first, second));

        var result = await service.RecommendAsync(new MagicRequest
        {
            Need = "Un ordinateur portable pour les études",
            Budget = 1000m
        });

        Assert.Equal(RecommendationMode.Fallback, result.Mode);
        Assert.Equal(new[] { 2, 1 }, result.Products.Select(product => product.ProductId));
        Assert.Equal(900m, result.Total);
        Assert.NotNull(result.Notice);
        Assert.Contains("secours", result.Notice);
    }

    [Fact]
    public async Task RecommendAsync_UtiliseLeSecoursSiLeTotalIaDepasseLeDepassementAutorise()
    {
        var productService = new FakeProductService();
        var tooExpensive = CreateProduct(1, 1200m);
        var fallbackProduct = CreateProduct(2, 900m);
        productService.Products.AddRange(new[] { tooExpensive, fallbackProduct });

        var assembler = new StubRecommendationAssembler
        {
            Selection = CreateSelection(1)
        };

        var service = CreateService(
            productService,
            assembler,
            CreateProfile(1000m),
            CreateCandidates(tooExpensive, fallbackProduct));

        var result = await service.RecommendAsync(new MagicRequest
        {
            Need = "Un ordinateur portable pour les études",
            Budget = 1000m
        });

        Assert.Equal(RecommendationMode.Fallback, result.Mode);
        var product = Assert.Single(result.Products);
        Assert.Equal(2, product.ProductId);
        Assert.Equal(900m, result.Total);
    }

    [Fact]
    public async Task RecommendAsync_AutoriseUnDepassementDansLaLimiteEtLeSignale()
    {
        var productService = new FakeProductService();
        var product = CreateProduct(1, 1100m);
        productService.Products.Add(product);

        var assembler = new StubRecommendationAssembler
        {
            Selection = CreateSelection(1)
        };

        var service = CreateService(
            productService,
            assembler,
            CreateProfile(1000m),
            CreateCandidates(product));

        var result = await service.RecommendAsync(new MagicRequest
        {
            Need = "Un ordinateur portable pour les études",
            Budget = 1000m
        });

        Assert.Equal(RecommendationMode.Ai, result.Mode);
        Assert.True(result.ExceedsBudget);
        Assert.Equal(1100m, result.Total);
        Assert.Equal(-100m, result.Remaining);
        Assert.NotNull(result.Notice);
        Assert.Contains("dépasse", result.Notice);
    }

    [Fact]
    public async Task RecommendAsync_RetourneAucunResultatSansCandidat()
    {
        var productService = new FakeProductService();
        var assembler = new StubRecommendationAssembler();

        var service = CreateService(
            productService,
            assembler,
            CreateProfile(1000m),
            Array.Empty<ProductCandidate>());

        var result = await service.RecommendAsync(new MagicRequest
        {
            Need = "Un ordinateur portable pour les études",
            Budget = 1000m
        });

        Assert.Equal(RecommendationMode.None, result.Mode);
        Assert.Empty(result.Products);
        Assert.Contains("Aucun produit", result.GlobalExplanation);
    }

    [Fact]
    public async Task RecommendAsync_RetombeSurLeCatalogueSiLAssemblageEchoue()
    {
        var productService = new FakeProductService();
        var product = CreateProduct(1, 500m);
        productService.Products.Add(product);

        var assembler = new StubRecommendationAssembler
        {
            Exception = new InvalidOperationException("Panne IA")
        };

        var service = CreateService(
            productService,
            assembler,
            CreateProfile(1000m),
            CreateCandidates(product));

        var result = await service.RecommendAsync(new MagicRequest
        {
            Need = "Un ordinateur portable pour les études",
            Budget = 1000m
        });

        Assert.Equal(RecommendationMode.Fallback, result.Mode);
        var selected = Assert.Single(result.Products);
        Assert.Equal(1, selected.ProductId);
    }

    [Fact]
    public async Task AdjustAsync_RendLaSelectionMoinsChereEtConserveLeContexte()
    {
        var productService = new FakeProductService();
        var first = CreateProduct(1, 1200m);
        var second = CreateProduct(2, 700m);
        productService.Products.AddRange(new[] { first, second });

        var assembler = new StubRecommendationAssembler
        {
            Selection = CreateSelection(2)
        };

        var service = CreateService(
            productService,
            assembler,
            CreateProfile(2000m),
            CreateCandidates(first, second));

        var outcome = await service.AdjustAsync(
            CreateContext(2000m, first, second),
            new MagicAdjustment { Kind = MagicAdjustmentKind.Cheaper });

        Assert.True(outcome.Success);
        Assert.NotNull(outcome.Result);
        Assert.NotNull(outcome.Changes);
        Assert.Equal(700m, outcome.Result.Total);
        Assert.Equal(1900m, outcome.Changes.PreviousTotal);
        Assert.Equal(-1200m, outcome.Changes.PriceDifference);
        Assert.Contains(outcome.Changes.KeptProducts, product => product.ProductId == 2);
        Assert.Contains(outcome.Changes.RemovedProducts, product => product.ProductId == 1);
        Assert.NotNull(assembler.LastGuidance);
        Assert.Contains("moins", assembler.LastGuidance.RequestedChange, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AdjustAsync_AppliqueUnNouveauBudgetStrict()
    {
        var productService = new FakeProductService();
        var first = CreateProduct(1, 1200m);
        var second = CreateProduct(2, 700m);
        productService.Products.AddRange(new[] { first, second });

        var assembler = new StubRecommendationAssembler
        {
            Selection = CreateSelection(2)
        };

        var service = CreateService(
            productService,
            assembler,
            CreateProfile(2000m),
            CreateCandidates(first, second));

        var outcome = await service.AdjustAsync(
            CreateContext(2000m, first, second),
            new MagicAdjustment
            {
                Kind = MagicAdjustmentKind.NewBudget,
                NewBudget = 800m
            });

        Assert.True(outcome.Success);
        Assert.NotNull(outcome.Result);
        Assert.NotNull(outcome.Changes);
        Assert.Equal(800m, outcome.AppliedBudget);
        Assert.Equal(700m, outcome.Result.Total);
        Assert.Equal(1900m, outcome.Changes.PreviousTotal);
        Assert.Contains("800", assembler.LastGuidance?.RequestedChange);
    }

    [Fact]
    public async Task AdjustAsync_RemplaceLeProduitChoisiEtExclutLAncien()
    {
        var productService = new FakeProductService();
        var first = CreateProduct(1, 1200m);
        var second = CreateProduct(2, 700m);
        var replacement = CreateProduct(3, 900m);
        productService.Products.AddRange(new[] { first, second, replacement });

        var assembler = new StubRecommendationAssembler
        {
            Selection = CreateSelection(2, 3)
        };

        var service = CreateService(
            productService,
            assembler,
            CreateProfile(2000m),
            CreateCandidates(first, second, replacement));

        var outcome = await service.AdjustAsync(
            CreateContext(2000m, first, second),
            new MagicAdjustment
            {
                Kind = MagicAdjustmentKind.ReplaceProduct,
                ProductId = 1
            });

        Assert.True(outcome.Success);
        Assert.NotNull(outcome.Changes);
        Assert.Contains(outcome.Changes.ReplacedProducts, product => product.ProductId == 1);
        Assert.Contains(outcome.Changes.KeptProducts, product => product.ProductId == 2);
        Assert.Contains(outcome.Changes.AddedProducts, product => product.ProductId == 3);
        Assert.Empty(outcome.Changes.RemovedProducts);
        Assert.NotNull(assembler.LastGuidance);
        Assert.Contains(1, assembler.LastGuidance.ExcludedProductIds);
    }

    [Fact]
    public async Task AdjustAsync_ChangeLaCategorieEtMetAJourLeContexte()
    {
        var productService = new FakeProductService();
        productService.Categories.Add(new Category { Id = 2, Name = "Smartphones" });

        var first = CreateProduct(1, 1200m);
        var phone = CreateProduct(3, 850m, 2, "Smartphones");
        productService.Products.AddRange(new[] { first, phone });

        var assembler = new StubRecommendationAssembler
        {
            Selection = CreateSelection(3)
        };

        var service = CreateService(
            productService,
            assembler,
            CreateProfile(2000m),
            CreateCandidates(first, phone));

        var outcome = await service.AdjustAsync(
            CreateContext(2000m, first),
            new MagicAdjustment
            {
                Kind = MagicAdjustmentKind.ChangeCategory,
                CategoryId = 2
            });

        Assert.True(outcome.Success);
        Assert.Equal(2, outcome.AppliedCategoryId);
        Assert.Equal("Smartphones", outcome.AppliedCategoryName);
        Assert.NotNull(outcome.Result);
        Assert.Equal(850m, outcome.Result.Total);
        Assert.NotNull(outcome.Changes);
        Assert.Contains(outcome.Changes.AddedProducts, product => product.ProductId == 3);
        Assert.Contains("Smartphones", outcome.Changes.AdjustmentLabel);
    }

    [Fact]
    public async Task AdjustAsync_ReduitLeNombreDeProduits()
    {
        var productService = new FakeProductService();
        var first = CreateProduct(1, 1200m);
        var second = CreateProduct(2, 700m);
        var third = CreateProduct(3, 900m);
        productService.Products.AddRange(new[] { first, second, third });

        var assembler = new StubRecommendationAssembler
        {
            Selection = CreateSelection(1, 2, 3)
        };

        var service = CreateService(
            productService,
            assembler,
            CreateProfile(3000m),
            CreateCandidates(first, second, third));

        var outcome = await service.AdjustAsync(
            CreateContext(3000m, first, second, third),
            new MagicAdjustment { Kind = MagicAdjustmentKind.FewerProducts });

        Assert.True(outcome.Success);
        Assert.NotNull(outcome.Result);
        Assert.Equal(2, outcome.Result.Products.Count);
        Assert.Equal(2, assembler.LastGuidance?.MaxRecommendations);
        Assert.NotNull(outcome.Changes);
        Assert.Contains(outcome.Changes.RemovedProducts, product => product.ProductId == 3);
    }

    [Fact]
    public async Task AdjustAsync_EchoueSiAucuneSelectionMoinsChereNEstPossible()
    {
        var productService = new FakeProductService();
        var product = CreateProduct(1, 100m);
        productService.Products.Add(product);

        var assembler = new StubRecommendationAssembler
        {
            Selection = CreateSelection(1)
        };

        var service = CreateService(
            productService,
            assembler,
            CreateProfile(1000m),
            CreateCandidates(product));

        var outcome = await service.AdjustAsync(
            CreateContext(1000m, product),
            new MagicAdjustment { Kind = MagicAdjustmentKind.Cheaper });

        Assert.False(outcome.Success);
        Assert.NotNull(outcome.ErrorMessage);
        Assert.Contains("plus", outcome.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AdjustAsync_RefuseUnProduitQuiNeFaitPasPartieDeLaSelection()
    {
        var productService = new FakeProductService();
        var product = CreateProduct(1, 500m);
        productService.Products.Add(product);

        var service = CreateService(
            productService,
            new StubRecommendationAssembler(),
            CreateProfile(1000m),
            CreateCandidates(product));

        var outcome = await service.AdjustAsync(
            CreateContext(1000m, product),
            new MagicAdjustment
            {
                Kind = MagicAdjustmentKind.ReplaceProduct,
                ProductId = 999
            });

        Assert.False(outcome.Success);
        Assert.Contains("fait pas partie", outcome.ErrorMessage);
    }

    private static MagicAdjustmentContext CreateContext(
        decimal budget,
        params Product[] products)
    {
        return new MagicAdjustmentContext
        {
            OriginalRequest = new MagicRequest
            {
                Need = "Un ordinateur portable pour les Ǹtudes",
                Budget = budget
            },
            CurrentBudget = budget,
            CurrentCategoryId = 1,
            CurrentCategoryName = "Ordinateurs portables",
            CurrentProducts = products
                .Select(product => new RecommendationItem
                {
                    ProductId = product.Id,
                    Name = product.Name,
                    Description = product.Description,
                    ImageUrl = product.ImageUrl,
                    CategoryName = product.Category?.Name ?? string.Empty,
                    Price = product.Price,
                    Stock = product.Stock,
                    Justification = "SǸlection actuelle.",
                    Role = "Essentiel"
                })
                .ToArray()
        };
    }

    private static TechZoneMagicService CreateService(
        FakeProductService productService,
        StubRecommendationAssembler assembler,
        NeedProfile profile,
        IReadOnlyList<ProductCandidate> candidates)
    {
        return new TechZoneMagicService(
            new StubNeedInterpreter { Profile = profile },
            new StubProductSelector { Candidates = candidates },
            assembler,
            productService,
            MicrosoftOptions.Create(new TechZoneMagicOptions()),
            new RecordingLogger<TechZoneMagicService>());
    }

    private static NeedProfile CreateProfile(decimal budget)
    {
        return new NeedProfile
        {
            OriginalNeed = "Un ordinateur portable pour les études",
            NormalizedNeed = "un ordinateur portable pour les etudes",
            CategoryId = 1,
            CategoryName = "Ordinateurs portables",
            Budget = budget,
            Keywords = new[] { "ordinateur", "portable", "etudes" }
        };
    }

    private static IReadOnlyList<ProductCandidate> CreateCandidates(params Product[] products)
    {
        return products
            .Select(product => new ProductCandidate
            {
                Product = product,
                Score = 100,
                CategoryMatch = true,
                KeywordMatches = 1
            })
            .ToArray();
    }

    private static AiSelectionResponse CreateSelection(params int[] productIds)
    {
        return new AiSelectionResponse
        {
            ResumeBesoin = "Une sélection adaptée",
            ExplicationGlobale = "Les produits répondent au besoin.",
            Produits = productIds
                .Select(productId => new AiSelectedProduct
                {
                    ProductId = productId,
                    Justification = "Correspond au besoin.",
                    Role = "Essentiel"
                })
                .ToList()
        };
    }

    private static Product CreateProduct(
        int id,
        decimal price,
        int categoryId = 1,
        string categoryName = "Ordinateurs portables")
    {
        return new Product
        {
            Id = id,
            Name = $"Produit {id}",
            Description = "Une description",
            Price = price,
            Stock = 5,
            SalesCount = 10,
            CategoryId = categoryId,
            Category = new Category { Id = categoryId, Name = categoryName },
            ImageUrl = $"/images/products/{id}.webp"
        };
    }
}
