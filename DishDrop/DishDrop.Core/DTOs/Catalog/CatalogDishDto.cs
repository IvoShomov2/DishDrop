namespace DishDrop.Core.DTOs.Catalog
{
    public class CatalogDishDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public string PortionText { get; set; } = "";

        public decimal Price { get; set; }

        public string? ImageUrl { get; set; }

        public bool IsAvailable { get; set; }
    }
}
