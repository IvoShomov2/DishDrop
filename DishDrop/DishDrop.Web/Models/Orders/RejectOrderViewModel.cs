using DishDrop.Core.DTOs.Orders;

namespace DishDrop.Web.Models.Orders
{
    public class RejectOrderViewModel
    {
        public RestaurantOrderDetailsDto Details { get; set; } = new RestaurantOrderDetailsDto();
        public RejectOrderFormModel Form { get; set; } = new RejectOrderFormModel();
    }
}
