namespace DishDrop.Core.DTOs.Cart
{
    public class CartDto
    {
        public int? RestaurantId { get; set; }
        public string? RestaurantName { get; set; }
        public string? RowVersion { get; set; }
        public string? AvailabilityMessage { get; set; }
        public bool CanViewMenu { get; set; }
        public List<CartItemDto> Items { get; set; } = new List<CartItemDto>();
        public int ItemCount => Items.Sum(item => item.Quantity);
        public decimal Subtotal => Items.Sum(item => item.LineTotal);
        public decimal DeliveryFee { get; set; }
        public decimal Total => Subtotal + DeliveryFee;
    }
}
