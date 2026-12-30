using DishDrop.Data.Enums;

namespace DishDrop.Core.DTOs.Orders
{
    public class OrderSummaryDto
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = "";
        public string RestaurantName { get; set; } = "";
        public DateTime CreatedAtUtc { get; set; }
        public decimal Total { get; set; }
        public string Currency { get; set; } = "EUR";
        public OrderStatus Status { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }
        public int ItemCount { get; set; }
        public bool IsActive => Status != OrderStatus.Completed && Status != OrderStatus.Rejected
            && Status != OrderStatus.Cancelled && Status != OrderStatus.Failed;
        public string StatusText => GetStatusText(Status);

        public static string GetStatusText(OrderStatus status) => status switch
        {
            OrderStatus.Ready => "Ready for pickup",
            OrderStatus.InDelivery => "Out for delivery",
            OrderStatus.Completed => "Delivered",
            OrderStatus.RequiresResolution => "Requires resolution",
            _ => status.ToString()
        };
        public string PaymentText => PaymentStatus switch
        {
            DishDrop.Data.Enums.PaymentStatus.RequiresReview => "Requires review",
            null => "Unavailable",
            _ => PaymentStatus.ToString()!
        };
    }
}
