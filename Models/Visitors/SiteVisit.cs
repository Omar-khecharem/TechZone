using System.ComponentModel.DataAnnotations;

namespace TechZone.Models.Visitors
{
    public class SiteVisit
    {
        public long Id { get; set; }

        [Required]
        [StringLength(64)]
        public string VisitorId { get; set; } = string.Empty;

        [StringLength(64)]
        public string? IpAddress { get; set; }

        [StringLength(1024)]
        public string? UserAgent { get; set; }

        [StringLength(1024)]
        public string? Path { get; set; }

        [StringLength(1024)]
        public string? Referrer { get; set; }

        [StringLength(128)]
        public string? Language { get; set; }

        [StringLength(8)]
        public string? Country { get; set; }

        [StringLength(32)]
        public string? DeviceType { get; set; }

        [StringLength(64)]
        public string? Browser { get; set; }

        [StringLength(64)]
        public string? Platform { get; set; }

        [StringLength(128)]
        public string? SessionId { get; set; }

        [StringLength(450)]
        public string? UserId { get; set; }

        public bool IsAuthenticated { get; set; }

        public DateTime VisitedAt { get; set; } = DateTime.UtcNow;
    }
}
