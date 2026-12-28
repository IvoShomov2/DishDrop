using DishDrop.Core.DTOs.Accounts;
using DishDrop.Core.DTOs.Cart;
using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Core.DTOs.Checkout
{
    public class CheckoutDto
    {
        public CartDto Cart { get; set; } = new CartDto();
        public List<CustomerAddressDto> Addresses { get; set; } = new List<CustomerAddressDto>();
        public IReadOnlyList<DeliveryDistrictDto> Districts { get; set; } = new List<DeliveryDistrictDto>();
        public string RecipientName { get; set; } = "";
        public string? PhoneNumber { get; set; }
        public string QuoteHash { get; set; } = "";
    }
}
