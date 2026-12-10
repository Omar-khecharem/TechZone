using Microsoft.AspNetCore.Identity;
namespace TechZone.Application.Abstractions.Accounts
{
    public interface IAccountService
    {
        Task<IdentityResult> RegisterAsync(string firstName, string lastName, string email, string password);

        Task<ApplicationUser?> GetByIdAsync(string userId);

        Task<IdentityResult> UpdateProfileAsync(
            string userId,
            string firstName,
            string lastName,
            string? phoneNumber,
            string? profilePictureUrl);
    }
}
