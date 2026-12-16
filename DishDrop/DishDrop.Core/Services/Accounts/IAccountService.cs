using DishDrop.Core.DTOs.Accounts;

namespace DishDrop.Core.Services.Accounts
{
    // Use a fresh DI scope for each mutation; dispose the scope after a failed save.
    public interface IAccountService
    {
        Task<AccountProfileDto?> GetProfileAsync(string userId);

        Task<List<string>> UpdateProfileAsync(string userId, string firstName, string lastName, string? phoneNumber);

        Task<bool> IsEligibleCustomerAsync(string userId);

        Task<AccountRegistrationResultDto> RegisterCustomerAsync(string firstName, string lastName, string email, string password);
    }
}
