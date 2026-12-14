namespace DishDrop.Core.DTOs.Restaurants
{
    public class DishDetailsDto
    {
        public int Id { get; set; }

        public int MenuCategoryId { get; set; }

        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public string PortionText { get; set; } = "";

        public decimal Price { get; set; }

        public string? ImageUrl { get; set; }

        public string? DisplayImageUrl { get; set; }

        public int DisplayOrder { get; set; }

        public bool IsActive { get; set; }

        public bool IsAvailable { get; set; }

        public string RowVersion { get; set; } = "";

        public bool HasOrders { get; set; }

        public bool HasCarts { get; set; }
    }
}
