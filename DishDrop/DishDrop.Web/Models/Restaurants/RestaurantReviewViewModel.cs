using System.ComponentModel.DataAnnotations;
using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantReviewViewModel
    {
        public RestaurantApplicationDetailsDto Details { get; set; } = null!;

        public RestaurantReviewFormModel Review { get; set; } = new RestaurantReviewFormModel();
    }
}
