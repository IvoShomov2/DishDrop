using System.ComponentModel.DataAnnotations;
using DishDrop.Core.Services.Restaurants;

namespace DishDrop.Web.Models.Restaurants
{
    public sealed class RestaurantApplicationViewModel
    {
        public RestaurantApplicationFormModel Form { get; set; } = new RestaurantApplicationFormModel();

        public ApplicationDetails? Details { get; set; }

        public IReadOnlyList<DistrictChoice> Districts { get; set; } = Array.Empty<DistrictChoice>();
    }

    public sealed class RestaurantReviewFormModel
    {
        [Required]
        public string RowVersion { get; set; } = "";

        [Required(ErrorMessage = "Въведете причина.")]
        [StringLength(500, MinimumLength = 3, ErrorMessage = "Причината трябва да е от 3 до 500 знака.")]
        [Display(Name = "Причина")]
        public string Reason { get; set; } = "";
    }

    public sealed class RestaurantReviewViewModel
    {
        public ApplicationDetails Details { get; set; } = null!;

        public RestaurantReviewFormModel Review { get; set; } = new RestaurantReviewFormModel();
    }

    public sealed class RestaurantApplicationListViewModel
    {
        public IReadOnlyList<ApplicationDetails> Applications { get; set; } = Array.Empty<ApplicationDetails>();
    }
}
