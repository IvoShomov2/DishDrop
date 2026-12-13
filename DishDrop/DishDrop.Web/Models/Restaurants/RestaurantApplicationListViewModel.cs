using System.ComponentModel.DataAnnotations;
using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantApplicationListViewModel
    {
        public IReadOnlyList<RestaurantApplicationDetailsDto> Applications { get; set; } = Array.Empty<RestaurantApplicationDetailsDto>();
    }
}
