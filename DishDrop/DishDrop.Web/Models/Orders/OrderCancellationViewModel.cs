using DishDrop.Core.DTOs.Orders;

namespace DishDrop.Web.Models.Orders
{
    public class OrderCancellationViewModel
    {
        public OrderDetailsDto Details { get; set; } = new OrderDetailsDto();
        public CancelOrderFormModel Form { get; set; } = new CancelOrderFormModel();
    }
}
