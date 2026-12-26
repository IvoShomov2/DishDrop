using System.ComponentModel.DataAnnotations;
using DishDrop.Data;

namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantInformationFormModel
    {
        public int RestaurantId { get; set; }

        [Required]
        public string RowVersion { get; set; } = "";

        [Display(Name = "Image (URL, optional)")]
        [StringLength(DataConstants.Restaurant.ImagePathMaxLength, ErrorMessage = "Image URL must be at most 500 characters.")]
        public string? ImageUrl { get; set; }

        [Required(ErrorMessage = "Enter a restaurant name.")]
        [StringLength(DataConstants.Restaurant.NameMaxLength, MinimumLength = 2, ErrorMessage = "Name must be 2 to 100 characters.")]
        [Display(Name = "Restaurant name")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Enter a description.")]
        [StringLength(DataConstants.Restaurant.DescriptionMaxLength, MinimumLength = 10, ErrorMessage = "Description must be 10 to 1000 characters.")]
        [Display(Name = "Description")]
        public string Description { get; set; } = "";

        [Required(ErrorMessage = "Enter an address.")]
        [StringLength(DataConstants.Restaurant.AddressMaxLength, ErrorMessage = "Address must be at most 300 characters.")]
        [Display(Name = "Address")]
        public string Address { get; set; } = "";

        [Required(ErrorMessage = "Enter a phone number.")]
        [StringLength(DataConstants.Restaurant.PhoneNumberMaxLength, ErrorMessage = "Phone must be at most 30 characters including separators.")]
        [RegularExpression(@"^\+?(?:[ -]*[0-9]){7,15}[ -]*$", ErrorMessage = "Enter 7–15 digits with an optional leading plus, spaces and hyphens.")]
        [Display(Name = "Phone")]
        public string PhoneNumber { get; set; } = "";

        [Range(1, int.MaxValue, ErrorMessage = "Choose a district from the list.")]
        [Display(Name = "Physical district")]
        public int DeliveryAreaId { get; set; }

        [Required(ErrorMessage = "Enter a delivery fee.")]
        [Range(typeof(decimal), "0", "99.99", ErrorMessage = "Fee must be 0 to 99.99 EUR.")]
        [Display(Name = "Delivery fee (EUR)")]
        public decimal? DeliveryFee { get; set; }
    }
}
