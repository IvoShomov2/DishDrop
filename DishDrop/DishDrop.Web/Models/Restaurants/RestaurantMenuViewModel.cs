using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantMenuViewModel
    {
        public RestaurantMenuDto Menu { get; set; } = new RestaurantMenuDto();

        public MenuCategoryDetailsDto? Category { get; set; }

        public DishDetailsDto? Dish { get; set; }

        public string ConfirmationAction { get; set; } = "";
    }
}
