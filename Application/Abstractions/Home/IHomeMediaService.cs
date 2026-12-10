using TechZone.Application.Dtos.Admin;

namespace TechZone.Application.Abstractions.Home
{
    public interface IHomeMediaService
    {
        Task<HomeMedia> GetAsync();

        Task<AdminOperationResult> UpdateAsync(
            string? heroVideoUrl,
            string? heroPosterUrl,
            string? promoImageUrl,
            int? heroProductId,
            int? dealProductId,
            string? dealTitle,
            string? dealText,
            int? dealDiscountPercent,
            DateTime? dealEndsAt);
    }
}
