namespace DishDrop.Core.DTOs.Cart
{
    public class CartItemDto
    {
        public int Id { get; set; }
        public int DishId { get; set; }
        public string Name { get; set; } = null!;
        public string? ImageUrl { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal => UnitPrice * Quantity;
        public bool CanIncrease { get; set; }
        public string? AvailabilityMessage { get; set; }
    }
}
