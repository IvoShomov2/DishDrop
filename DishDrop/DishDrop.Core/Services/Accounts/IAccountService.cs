using DishDrop.Core.DTOs.Accounts;

namespace DishDrop.Core.Services.Accounts
{
    // Use a fresh DI scope for each mutation; dispose the scope after a failed save.
    public interface IAccountService
    {
        Task<AccountRegistrationResultDto> RegisterCustomerAsync(string firstName, string lastName, string email, string password);
    }
}
