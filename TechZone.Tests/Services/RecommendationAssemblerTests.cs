using MicrosoftOptions = Microsoft.Extensions.Options.Options;
using TechZone.Interfaces;
using TechZone.Models;
using TechZone.Models.Recommendations;
using TechZone.Options;
using TechZone.Services;
using TechZone.Tests.Support;

namespace TechZone.Tests.Services;

public sealed class RecommendationAssemblerTests
{
    [Fact]
    public async Task TrySelectAsync_AccepteUneSelectionValideEtLaNettoie()
    {
        var aiClient = new FakeCloudflareAiClient
        {
            Result = CloudflareAiResult.Success("""
                Voici la sélection :
                {"resumeBesoin":"Portable pour les études","explicationGlobale":"Deux produits cohérents","produits":[{"productId":1,"justification":"Léger et autonome","role":"Essentiel"}]}
                """)
        };
        var assembler = CreateAssembler(aiClient);

        var selection = await assembler.TrySelectAsync(
            CreateProfile(),
            new[] { CreateCandidate(1, "Portable Etude") });

        Assert.NotNull(selection);
        Assert.Equal("Portable pour les études", selection.ResumeBesoin);
        var product = Assert.Single(selection.Produits);
        Assert.Equal(1, product.ProductId);
        Assert.Equal("Léger et autonome", product.Justification);
        Assert.Equal("Essentiel", product.Role);
    }

    [Fact]
    public async Task TrySelectAsync_RefuseUnProduitInvente()
    {
        var aiClient = new FakeCloudflareAiClient
        {
            Result = CloudflareAiResult.Success("""
                {"resumeBesoin":"Besoin","explicationGlobale":"Test","produits":[{"productId":99,"justification":"Inventé","role":"Test"}]}
                """)
        };
        var assembler = CreateAssembler(aiClient);

        var selection = await assembler.TrySelectAsync(
            CreateProfile(),
            new[] { CreateCandidate(1, "Portable Etude") });

        Assert.Null(selection);
    }

    [Fact]
    public async Task TrySelectAsync_RefuseUnDoublon()
    {
        var aiClient = new FakeCloudflareAiClient
        {
            Result = CloudflareAiResult.Success("""
                {"resumeBesoin":"Besoin","explicationGlobale":"Test","produits":[{"productId":1,"justification":"Premier","role":"Test"},{"productId":1,"justification":"Deuxième","role":"Test"}]}
                """)
        };
        var assembler = CreateAssembler(aiClient);

        var selection = await assembler.TrySelectAsync(
            CreateProfile(),
            new[] { CreateCandidate(1, "Portable Etude") });

        Assert.Null(selection);
    }

    [Theory]
    [InlineData("Ceci n'est pas du JSON.")]
    [InlineData("{\"resumeBesoin\":\"Besoin\",\"produits\":[]}")]
    [InlineData("{\"resumeBesoin\":\"Besoin\",\"produits\":null}")]
    public async Task TrySelectAsync_RefuseUneReponseInvalide(string response)
    {
        var aiClient = new FakeCloudflareAiClient
        {
            Result = CloudflareAiResult.Success(response)
        };
        var assembler = CreateAssembler(aiClient);

        var selection = await assembler.TrySelectAsync(
            CreateProfile(),
            new[] { CreateCandidate(1, "Portable Etude") });

        Assert.Null(selection);
    }

    [Fact]
    public async Task TrySelectAsync_RefuseUnProduitIndisponible()
    {
        var aiClient = new FakeCloudflareAiClient
        {
            Result = CloudflareAiResult.Success("""
                {"resumeBesoin":"Besoin","explicationGlobale":"Test","produits":[{"productId":1,"justification":"Indisponible","role":"Test"}]}
                """)
        };
        var assembler = CreateAssembler(aiClient);

        var selection = await assembler.TrySelectAsync(
            CreateProfile(),
            new[] { CreateCandidate(1, "Portable Etude", stock: 0) });

        Assert.Null(selection);
        Assert.Empty(aiClient.Requests);
    }

    [Fact]
    public async Task TrySelectAsync_RetourneNullSiLeClientEchoue()
    {
        var aiClient = new FakeCloudflareAiClient
        {
            Result = CloudflareAiResult.Failure(
                CloudflareAiErrorCode.Disabled,
                "Désactivé")
        };
        var assembler = CreateAssembler(aiClient);

        var selection = await assembler.TrySelectAsync(
            CreateProfile(),
            new[] { CreateCandidate(1, "Portable Etude") });

        Assert.Null(selection);
    }

    private static RecommendationAssembler CreateAssembler(ICloudflareAiClient aiClient)
    {
        return new RecommendationAssembler(
            aiClient,
            MicrosoftOptions.Create(new TechZoneMagicOptions()),
            new RecordingLogger<RecommendationAssembler>());
    }

    private static NeedProfile CreateProfile()
    {
        return new NeedProfile
        {
            OriginalNeed = "Un ordinateur portable pour les études",
            NormalizedNeed = "un ordinateur portable pour les etudes",
            CategoryId = 1,
            CategoryName = "Ordinateurs portables",
            Budget = 1800m,
            Keywords = new[] { "ordinateur", "portable", "etudes" }
        };
    }

    private static ProductCandidate CreateCandidate(int id, string name, int stock = 5)
    {
        return new ProductCandidate
        {
            Product = new Product
            {
                Id = id,
                Name = name,
                Description = "Une description",
                Price = 1500m,
                Stock = stock,
                SalesCount = 12,
                CategoryId = 1,
                Category = new Category { Id = 1, Name = "Ordinateurs portables" },
                ImageUrl = $"/images/products/{id}.webp"
            },
            Score = 150
        };
    }
}
