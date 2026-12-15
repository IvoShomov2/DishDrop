namespace DishDrop.Core.DTOs.Catalog
{
    public class CatalogCategoryDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public List<CatalogDishDto> Dishes { get; set; } = new List<CatalogDishDto>();
    }
}
