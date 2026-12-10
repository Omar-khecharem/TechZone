using System.ComponentModel.DataAnnotations;

namespace TechZone.Domain.Consent
{
    public class CookieConsentRecord
    {
        public int Id { get; set; }

        [Required]
        [StringLength(64)]
        public string VisitorId { get; set; } = string.Empty;

        public bool Necessary { get; set; } = true;

        public bool Analytics { get; set; }

        public bool Marketing { get; set; }

        public bool Preferences { get; set; }

        [StringLength(20)]
        public string Version { get; set; } = "1.0";

        [StringLength(64)]
        public string? IpAddress { get; set; }

        [StringLength(512)]
        public string? UserAgent { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
