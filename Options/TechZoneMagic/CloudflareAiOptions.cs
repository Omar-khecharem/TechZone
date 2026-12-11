using System.ComponentModel.DataAnnotations;

namespace TechZone.Options.TechZoneMagic;

public sealed class CloudflareAiOptions
{
    public const string SectionName = "CloudflareAi";

    public bool Enabled { get; set; }

    [Required(ErrorMessage = "CloudflareAi:AccountId est obligatoire lorsque Cloudflare Workers AI est activé.")]
    public string AccountId { get; set; } = string.Empty;

    [Required(ErrorMessage = "CloudflareAi:ApiToken est obligatoire lorsque Cloudflare Workers AI est activé.")]
    public string ApiToken { get; set; } = string.Empty;

    [Required(ErrorMessage = "CloudflareAi:Model est obligatoire lorsque Cloudflare Workers AI est activé.")]
    public string Model { get; set; } = string.Empty;

    [Required(ErrorMessage = "CloudflareAi:BaseUrl est obligatoire.")]
    public string BaseUrl { get; set; } = "https://api.cloudflare.com/client/v4";

    [Range(1, 120, ErrorMessage = "CloudflareAi:TimeoutSeconds doit être compris entre 1 et 120 secondes.")]
    public int TimeoutSeconds { get; set; } = 10;
}
