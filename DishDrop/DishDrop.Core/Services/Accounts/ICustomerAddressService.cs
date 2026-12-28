using DishDrop.Core.DTOs.Accounts;

namespace DishDrop.Core.Services.Accounts
{
    public interface ICustomerAddressService
    {
        Task<List<CustomerAddressDto>> GetAddressesAsync(string userId);

        Task<CustomerAddressDto?> GetAddressAsync(string userId, int id);

        Task<string?> ValidateAddressAsync(CustomerAddressInputDto input);
        Task<string?> StageAddressAsync(string userId, CustomerAddressInputDto input);

        Task<string?> AddAddressAsync(string userId, CustomerAddressInputDto input);

        Task<string?> EditAddressAsync(string userId, int id, CustomerAddressInputDto input);

        Task<string?> DeleteAddressAsync(string userId, int id);
    }
}
