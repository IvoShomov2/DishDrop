using DishDrop.Core.DTOs.Checkout;
using DishDrop.Core.DTOs.Accounts;

namespace DishDrop.Core.Services.Checkout
{
    public interface ICheckoutService
    {
        Task<CheckoutDto?> GetCheckoutAsync(string userId);
        Task<CheckoutResultDto> PlaceOrderAsync(string userId, int addressId, string phone, string? note, Guid token, string quoteHash, CustomerAddressInputDto? newAddress = null, bool saveAddress = false);
        Task<string?> GetConfirmationAsync(string userId, string orderNumber);
    }
}
