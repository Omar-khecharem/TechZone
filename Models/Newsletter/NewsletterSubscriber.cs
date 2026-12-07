using System.ComponentModel.DataAnnotations;

namespace TechZone.Models.Newsletter
{
    public class NewsletterSubscriber
    {
        public int Id { get; set; }

        [Required]
        [StringLength(320)]
        public string Email { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Source { get; set; }

        [StringLength(64)]
        public string? IpAddress { get; set; }

        [StringLength(512)]
        public string? UserAgent { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
