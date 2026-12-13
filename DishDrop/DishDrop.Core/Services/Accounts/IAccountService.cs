using DishDrop.Core.DTOs.Accounts;

namespace DishDrop.Core.Services.Accounts
{
    public interface IAccountService
    {
        Task<AccountRegistrationResultDto> RegisterCustomerAsync(string firstName, string lastName, string email, string password);
    }
}
