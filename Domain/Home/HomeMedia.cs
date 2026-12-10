using System.ComponentModel.DataAnnotations;

namespace TechZone.Domain.Home
{
    public class HomeMedia
    {
        public int Id { get; set; }

        [StringLength(500)]
        public string? HeroVideoUrl { get; set; }

        [StringLength(500)]
        public string? HeroPosterUrl { get; set; }

        [StringLength(500)]
        public string? PromoImageUrl { get; set; }

        public int? HeroProductId { get; set; }

        public int? DealProductId { get; set; }

        [StringLength(200)]
        public string? DealTitle { get; set; }

        [StringLength(300)]
        public string? DealText { get; set; }

        public int? DealDiscountPercent { get; set; }

        public DateTime? DealEndsAt { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
