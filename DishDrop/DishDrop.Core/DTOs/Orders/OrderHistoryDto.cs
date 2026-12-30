namespace DishDrop.Core.DTOs.Orders
{
    public class OrderHistoryDto
    {
        public string Status { get; set; } = "";
        public DateTime ChangedAtUtc { get; set; }
        public string Reason { get; set; } = "";
    }
}
