namespace DishDrop.Core.DTOs.Orders
{
    public class RestaurantOrderListDto
    {
        public string RestaurantName { get; set; } = "";
        public bool CompletionOnly { get; set; }
        public bool IsSuspended { get; set; }
        public List<OrderSummaryDto> Orders { get; set; } = new List<OrderSummaryDto>();
    }
}
