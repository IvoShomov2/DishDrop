namespace DishDrop.Core.DTOs.Restaurants
{
    public class RestaurantMenuDto
    {
        public string RestaurantName { get; set; } = "";

        public string RowVersion { get; set; } = "";

        public bool CanEdit { get; set; }

        public List<MenuCategoryDetailsDto> Categories { get; set; } = new List<MenuCategoryDetailsDto>();
    }
}
