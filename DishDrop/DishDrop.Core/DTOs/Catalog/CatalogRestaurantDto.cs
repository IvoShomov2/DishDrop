namespace DishDrop.Core.DTOs.Catalog
{
    public class CatalogRestaurantDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public string? ImageUrl { get; set; }

        public decimal DeliveryFee { get; set; }

        public string Address { get; set; } = "";

        public string District { get; set; } = "";

        public string PhoneNumber { get; set; } = "";

        public bool IsOpen { get; set; }

        public bool IsAcceptingOrders { get; set; }

        public string AvailabilityText { get; set; } = "";

        public string TodayHours { get; set; } = "";
    }
}
