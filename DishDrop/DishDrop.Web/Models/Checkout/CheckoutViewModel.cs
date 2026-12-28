using DishDrop.Core.DTOs.Checkout;

namespace DishDrop.Web.Models.Checkout
{
    public class CheckoutViewModel
    {
        public CheckoutDto Details { get; set; } = new CheckoutDto();
        public CheckoutFormModel Form { get; set; } = new CheckoutFormModel();
    }
}
