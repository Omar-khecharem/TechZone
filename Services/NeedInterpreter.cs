using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using TechZone.Interfaces;
using TechZone.Models;
using TechZone.Models.Recommendations;
using TechZone.Options;

namespace TechZone.Services;

public sealed class NeedInterpreter : INeedInterpreter
{
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "a", "au", "aux", "avec", "besoin", "bien", "bon", "budget", "ce", "cet",
        "cette", "ces", "cherche", "conseille", "dans", "de", "des", "dinar",
        "dinars", "dollars", "dt", "du", "elle", "elles", "en", "environ", "est",
        "et", "euro", "euros", "grand", "grande", "il", "ils", "je", "jusqu",
        "la", "le", "les", "leur", "leurs", "ma", "max", "maximum", "meilleur",
        "meilleure", "mes", "mon", "mon", "nouveau", "nouvelle", "nous", "ou",
        "pas", "petit", "petite", "plus", "pour", "prix", "produit", "produits",
        "que", "qui", "quoi", "recommande", "sont", "souhaite", "sous", "sur",
        "tnd", "ton", "tu", "un", "une", "usd", "veux", "vous", "voudrais"
    };

    private static readonly Dictionary<string, string[]> CategorySynonyms = new(StringComparer.Ordinal)
    {
        ["ordinateurs portables"] = new[]
        {
            "ordinateur portable", "ordinateurs portables", "portable", "portables",
            "laptop", "laptops", "pc portable", "pc portables", "notebook", "notebooks",
            "ultrabook", "ultrabooks", "macbook", "macbooks", "ordinateur", "ordinateurs",
            "pc"
        },
        ["smartphones"] = new[]
        {
            "smartphone", "smartphones", "telephone", "telephones", "mobile",
            "mobiles", "phone", "phones", "iphone", "iphones", "android",
            "galaxy", "pixel", "redmi", "xiaomi"
        },
        ["accessoires"] = new[]
        {
            "accessoire", "accessoires", "casque", "casques", "ecouteur", "ecouteurs",
            "chargeur", "chargeurs", "powerbank", "power bank", "batterie", "batteries",
            "webcam", "webcams", "ssd portable", "disque externe", "disque dur externe",
            "enceinte", "enceintes"
        },
        ["ecrans"] = new[]
        {
            "ecran", "ecrans", "moniteur", "moniteurs", "monitor", "monitors",
            "display", "displays"
        },
        ["claviers souris"] = new[]
        {
            "clavier", "claviers", "souris", "keyboard", "keyboards", "mouse", "mice",
            "clavier mecanique", "claviers mecaniques", "clavier gaming", "souris gaming"
        },
        ["composants pc"] = new[]
        {
            "composant", "composants", "processeur", "processeurs", "cpu",
            "carte graphique", "cartes graphiques", "gpu", "ram", "memoire", "memoires",
            "ssd", "ssds", "nvme", "alimentation", "alimentations", "boitier", "boitiers",
            "carte mere", "cartes meres", "motherboard", "ventilateur", "ventilateurs",
            "watercooling"
        },
        ["reseau peripheriques"] = new[]
        {
            "reseau", "reseaux", "routeur", "routeurs", "wifi", "wi fi", "switch",
            "switches", "repeteur", "repeteurs", "ethernet", "rj45", "nas",
            "cable reseau", "cables reseau"
        }
    };

    private static readonly Regex BudgetWithCurrencyRegex = new(
        @"(?<amount>\d{1,3}(?: \d{3})+(?:[.,]\d{1,2})?|\d+(?:[.,]\d{1,2})?)\s*(?:dt|tnd|dinars?|eur|euros?|usd|dollars?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex BudgetKeywordRegex = new(
        @"(?:budget|prix|max(?:imum)?|jusqu a|environ)\s*(?:de|:)?\s*(?<amount>\d{1,3}(?: \d{3})+(?:[.,]\d{1,2})?|\d+(?:[.,]\d{1,2})?)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private readonly IProductService _productService;
    private readonly TechZoneMagicOptions _options;

    public NeedInterpreter(
        IProductService productService,
        IOptions<TechZoneMagicOptions> options)
    {
        _productService = productService;
        _options = options.Value;
    }

    public async Task<NeedProfile> InterpretAsync(
        MagicRequest request,
        CancellationToken cancellationToken = default)
    {
        var originalNeed = TextNormalizer.Truncate(
            TextNormalizer.StripControlCharacters(request?.Need),
            Math.Clamp(_options.MaxNeedLength, 1, 2000));
        var normalizedNeed = TextNormalizer.Normalize(originalNeed);
        var budget = request?.Budget is > 0
            ? decimal.Round(request.Budget.Value, 2, MidpointRounding.AwayFromZero)
            : ParseBudget(normalizedNeed);

        var categories = await _productService.GetCategoriesAsync();
        cancellationToken.ThrowIfCancellationRequested();

        var (categoryId, categoryName) = DetectCategory(normalizedNeed, categories);

        return new NeedProfile
        {
            OriginalNeed = originalNeed,
            NormalizedNeed = normalizedNeed,
            Keywords = ExtractKeywords(normalizedNeed),
            CategoryId = categoryId,
            CategoryName = categoryName,
            Budget = budget
        };
    }

    private static (int? CategoryId, string? CategoryName) DetectCategory(
        string normalizedNeed,
        IReadOnlyList<Category> categories)
    {
        if (string.IsNullOrWhiteSpace(normalizedNeed) || categories.Count == 0)
        {
            return (null, null);
        }

        (int Id, string Name, string Phrase)? bestMatch = null;

        foreach (var category in categories)
        {
            foreach (var phrase in GetCategoryPhrases(category.Name))
            {
                var normalizedPhrase = TextNormalizer.Normalize(phrase);

                if (!TextNormalizer.ContainsPhrase(normalizedNeed, normalizedPhrase))
                {
                    continue;
                }

                if (bestMatch is null || normalizedPhrase.Length > bestMatch.Value.Phrase.Length)
                {
                    bestMatch = (category.Id, category.Name, normalizedPhrase);
                }
            }
        }

        return bestMatch is null
            ? (null, null)
            : (bestMatch.Value.Id, bestMatch.Value.Name);
    }

    private static IEnumerable<string> GetCategoryPhrases(string categoryName)
    {
        var normalizedCategoryName = TextNormalizer.Normalize(categoryName);

        if (string.IsNullOrWhiteSpace(normalizedCategoryName))
        {
            yield break;
        }

        yield return normalizedCategoryName;

        if (CategorySynonyms.TryGetValue(normalizedCategoryName, out var synonyms))
        {
            foreach (var synonym in synonyms)
            {
                yield return synonym;
            }
        }
    }

    private static IReadOnlyList<string> ExtractKeywords(string normalizedNeed)
    {
        if (string.IsNullOrWhiteSpace(normalizedNeed))
        {
            return Array.Empty<string>();
        }

        return normalizedNeed
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Length >= 3)
            .Where(word => !word.All(char.IsDigit))
            .Where(word => !StopWords.Contains(word))
            .Distinct(StringComparer.Ordinal)
            .Take(12)
            .ToArray();
    }

    private static decimal? ParseBudget(string normalizedNeed)
    {
        if (string.IsNullOrWhiteSpace(normalizedNeed))
        {
            return null;
        }

        var match = BudgetWithCurrencyRegex.Match(normalizedNeed);

        if (!match.Success)
        {
            match = BudgetKeywordRegex.Match(normalizedNeed);
        }

        if (!match.Success)
        {
            return null;
        }

        var rawAmount = match.Groups["amount"].Value
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace(',', '.');

        if (!decimal.TryParse(
                rawAmount,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var amount) ||
            amount <= 0 ||
            amount > 100_000_000m)
        {
            return null;
        }

        return decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
    }
}
