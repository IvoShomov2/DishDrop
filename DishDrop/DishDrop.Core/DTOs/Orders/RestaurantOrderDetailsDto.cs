namespace DishDrop.Core.DTOs.Orders
{
    public class RestaurantOrderDetailsDto
    {
        public OrderSummaryDto Summary { get; set; } = new OrderSummaryDto();
        public decimal Subtotal { get; set; }
        public decimal DeliveryFee { get; set; }
        public string? Note { get; set; }
        public string RowVersion { get; set; } = "";
        public bool CompletionOnly { get; set; }
        public bool CanReview { get; set; }
        public bool CanPrepare { get; set; }
        public bool CanMarkReady { get; set; }
        public List<OrderLineDto> Items { get; set; } = new List<OrderLineDto>();
        public List<OrderHistoryDto> History { get; set; } = new List<OrderHistoryDto>();
    }
}
