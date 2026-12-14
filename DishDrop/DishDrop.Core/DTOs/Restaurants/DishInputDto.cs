namespace DishDrop.Core.DTOs.Restaurants
{
    public class DishInputDto
    {
        public int MenuCategoryId { get; set; }

        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public string PortionText { get; set; } = "";

        public decimal? Price { get; set; }

        public string? ImageUrl { get; set; }

        public int DisplayOrder { get; set; }

        public bool IsActive { get; set; } = true;

        public bool IsAvailable { get; set; } = true;
    }
}
