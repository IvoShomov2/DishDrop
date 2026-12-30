namespace DishDrop.Core.DTOs.Orders
{
    public class OrderDetailsDto
    {
        public OrderSummaryDto Summary { get; set; } = new OrderSummaryDto();
        public decimal Subtotal { get; set; }
        public decimal DeliveryFee { get; set; }
        public string? RecipientName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
        public string? Entrance { get; set; }
        public string? Floor { get; set; }
        public string? Apartment { get; set; }
        public string? Building { get; set; }
        public string? DeliveryInstructions { get; set; }
        public string? Note { get; set; }
        public string RowVersion { get; set; } = "";
        public bool CanCancel { get; set; }
        public List<OrderLineDto> Items { get; set; } = new List<OrderLineDto>();
        public List<OrderHistoryDto> History { get; set; } = new List<OrderHistoryDto>();
    }
}
