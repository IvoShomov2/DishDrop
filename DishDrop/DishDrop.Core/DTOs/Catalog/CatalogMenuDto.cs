namespace DishDrop.Core.DTOs.Catalog
{
    public class CatalogMenuDto
    {
        public CatalogRestaurantDto Restaurant { get; set; } = new CatalogRestaurantDto();

        public List<CatalogCategoryDto> Categories { get; set; } = new List<CatalogCategoryDto>();
    }
}
