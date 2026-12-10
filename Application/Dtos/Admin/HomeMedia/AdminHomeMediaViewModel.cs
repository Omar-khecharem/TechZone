using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace TechZone.Application.Dtos.Admin.HomeMedia
{
    public class AdminHomeMediaViewModel
    {
        public IReadOnlyList<SelectListItem> ProductOptions { get; set; } =
            Array.Empty<SelectListItem>();

        [Display(Name = "Produit mis en avant dans le hero")]
        public int? HeroProductId { get; set; }

        [Display(Name = "Produit de l'offre de la semaine")]
        public int? DealProductId { get; set; }

        [StringLength(200)]
        [Display(Name = "Titre de l'offre de la semaine")]
        public string? DealTitle { get; set; }

        [StringLength(300)]
        [Display(Name = "Texte de l'offre de la semaine")]
        public string? DealText { get; set; }

        [Range(0, 100, ErrorMessage = "La remise doit être comprise entre 0 et 100 %.")]
        [Display(Name = "Remise affichée (%)")]
        public int? DealDiscountPercent { get; set; }

        [Display(Name = "Fin de l'offre")]
        [DataType(DataType.DateTime)]
        public DateTime? DealEndsAt { get; set; }

        [StringLength(500)]
        [Display(Name = "URL de la vidéo du hero")]
        public string? HeroVideoUrl { get; set; }

        [StringLength(500)]
        [Display(Name = "URL de l'image poster du hero")]
        public string? HeroPosterUrl { get; set; }

        [StringLength(500)]
        [Display(Name = "URL de l'image de la promotion")]
        public string? PromoImageUrl { get; set; }

        [Display(Name = "Vidéo du hero")]
        public IFormFile? HeroVideoFile { get; set; }

        [Display(Name = "Image poster du hero")]
        public IFormFile? HeroPosterFile { get; set; }

        [Display(Name = "Image de la promotion")]
        public IFormFile? PromoImageFile { get; set; }

        [Display(Name = "Supprimer la vidéo")]
        public bool RemoveHeroVideo { get; set; }

        [Display(Name = "Supprimer l'image poster")]
        public bool RemoveHeroPoster { get; set; }

        [Display(Name = "Supprimer l'image de la promotion")]
        public bool RemovePromoImage { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public string EffectiveHeroVideoUrl =>
            RemoveHeroVideo ? string.Empty : HeroVideoUrl ?? string.Empty;

        public string EffectiveHeroPosterUrl =>
            RemoveHeroPoster ? string.Empty : HeroPosterUrl ?? string.Empty;

        public string EffectivePromoImageUrl =>
            RemovePromoImage ? string.Empty : PromoImageUrl ?? string.Empty;
    }
}
