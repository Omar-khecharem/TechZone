using MicrosoftOptions = Microsoft.Extensions.Options.Options;
using TechZone.Models;
using TechZone.Models.Recommendations;
using TechZone.Options;
using TechZone.Services;
using TechZone.Tests.Support;

namespace TechZone.Tests.Services;

public sealed class NeedInterpreterTests
{
    [Fact]
    public async Task InterpretAsync_DetecteLaCategorieEtLeBudgetDepuisLeTexte()
    {
        var productService = CreateProductService();
        var interpreter = new NeedInterpreter(
            productService,
            MicrosoftOptions.Create(new TechZoneMagicOptions()));

        var profile = await interpreter.InterpretAsync(new MagicRequest
        {
            Need = "Je cherche un ordinateur portable pour les études avec un budget de 2 500 DT."
        });

        Assert.Equal(1, profile.CategoryId);
        Assert.Equal("Ordinateurs portables", profile.CategoryName);
        Assert.Equal(2500m, profile.Budget);
        Assert.Contains("etudes", profile.Keywords);
        Assert.Contains("portable", profile.Keywords);
        Assert.DoesNotContain("budget", profile.Keywords);
        Assert.DoesNotContain("cherche", profile.Keywords);
    }

    [Fact]
    public async Task InterpretAsync_UtiliseLeBudgetExpliciteEnPriorite()
    {
        var productService = CreateProductService();
        var interpreter = new NeedInterpreter(
            productService,
            MicrosoftOptions.Create(new TechZoneMagicOptions()));

        var profile = await interpreter.InterpretAsync(new MagicRequest
        {
            Need = "Un smartphone pour la photo et les vidéos, budget 900 DT.",
            Budget = 1200m
        });

        Assert.Equal(2, profile.CategoryId);
        Assert.Equal(1200m, profile.Budget);
    }

    [Fact]
    public async Task InterpretAsync_NeDetecteAucuneCategorieSansCorrespondance()
    {
        var productService = CreateProductService();
        var interpreter = new NeedInterpreter(
            productService,
            MicrosoftOptions.Create(new TechZoneMagicOptions()));

        var profile = await interpreter.InterpretAsync(new MagicRequest
        {
            Need = "Je veux quelque chose de fiable pour travailler."
        });

        Assert.Null(profile.CategoryId);
        Assert.Null(profile.CategoryName);
        Assert.Null(profile.Budget);
    }

    private static FakeProductService CreateProductService()
    {
        var productService = new FakeProductService();
        productService.Categories.Add(new Category { Id = 1, Name = "Ordinateurs portables" });
        productService.Categories.Add(new Category { Id = 2, Name = "Smartphones" });
        productService.Categories.Add(new Category { Id = 3, Name = "Accessoires" });
        productService.Categories.Add(new Category { Id = 4, Name = "Écrans" });

        return productService;
    }
}
