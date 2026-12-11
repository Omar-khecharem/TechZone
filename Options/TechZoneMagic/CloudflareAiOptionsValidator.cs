using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace TechZone.Options.TechZoneMagic;

public sealed class CloudflareAiOptionsValidator : IValidateOptions<CloudflareAiOptions>
{
    public ValidateOptionsResult Validate(string? name, CloudflareAiOptions options)
    {
        if (!options.Enabled)
        {
            return ValidateOptionsResult.Success;
        }

        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.AccountId))
        {
            failures.Add("CloudflareAi:AccountId est obligatoire. Renseignez CLOUDFLARE_ACCOUNT_ID dans .env ou la variable d'environnement correspondante.");
        }

        if (string.IsNullOrWhiteSpace(options.ApiToken))
        {
            failures.Add("CloudflareAi:ApiToken est obligatoire. Renseignez CLOUDFLARE_API_TOKEN dans .env ou la variable d'environnement correspondante.");
        }
        else if (options.ApiToken.IndexOfAny(new[] { '\r', '\n' }) >= 0)
        {
            failures.Add("CloudflareAi:ApiToken contient des caractères invalides.");
        }

        if (string.IsNullOrWhiteSpace(options.Model))
        {
            failures.Add("CloudflareAi:Model est obligatoire. Renseignez CLOUDFLARE_AI_MODEL avec l'identifiant exact du modèle Cloudflare Workers AI.");
        }
        else if (!Regex.IsMatch(options.Model, @"^[A-Za-z0-9@._/-]+$"))
        {
            failures.Add("CloudflareAi:Model contient des caractères non autorisés.");
        }

        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps)
        {
            failures.Add("CloudflareAi:BaseUrl doit être une URL HTTPS absolue, par exemple https://api.cloudflare.com/client/v4.");
        }

        if (options.TimeoutSeconds is < 1 or > 120)
        {
            failures.Add("CloudflareAi:TimeoutSeconds doit être compris entre 1 et 120 secondes.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
