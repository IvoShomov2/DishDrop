using System.ComponentModel.DataAnnotations;
using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantReviewFormModel
    {
        [Required]
        public string RowVersion { get; set; } = "";

        [Required(ErrorMessage = "Въведете причина.")]
        [StringLength(500, MinimumLength = 3, ErrorMessage = "Причината трябва да е от 3 до 500 знака.")]
        [Display(Name = "Причина")]
        public string Reason { get; set; } = "";
    }
}
