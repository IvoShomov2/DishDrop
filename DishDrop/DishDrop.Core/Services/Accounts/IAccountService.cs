namespace DishDrop.Core.Services.Accounts
{
    public interface IAccountService
    {
        Task<AccountRegistrationResult> RegisterCustomerAsync(string firstName, string lastName, string email, string password);
    }
}
