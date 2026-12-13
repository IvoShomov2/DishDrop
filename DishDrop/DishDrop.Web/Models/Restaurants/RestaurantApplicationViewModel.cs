using System.ComponentModel.DataAnnotations;
using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantApplicationViewModel
    {
        public RestaurantApplicationFormModel Form { get; set; } = new RestaurantApplicationFormModel();

        public RestaurantApplicationDetailsDto? Details { get; set; }

        public IReadOnlyList<DeliveryDistrictDto> Districts { get; set; } = Array.Empty<DeliveryDistrictDto>();
    }
}
