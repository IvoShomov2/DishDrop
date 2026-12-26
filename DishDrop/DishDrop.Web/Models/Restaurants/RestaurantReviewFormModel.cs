using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantReviewFormModel
    {
        [Required]
        public string RowVersion { get; set; } = "";

        [Required(ErrorMessage = "Enter a reason.")]
        [StringLength(500, MinimumLength = 3, ErrorMessage = "Reason must be 3 to 500 characters.")]
        [Display(Name = "Reason")]
        public string Reason { get; set; } = "";
    }
}
