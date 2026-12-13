using System.ComponentModel.DataAnnotations;
using DishDrop.Data;

namespace DishDrop.Core.DTOs.Restaurants
{
    public class RestaurantInformationDto
    {
        [Required, StringLength(DataConstants.Restaurant.NameMaxLength, MinimumLength = 2)]
        public string Name { get; set; } = "";

        [Required, StringLength(DataConstants.Restaurant.DescriptionMaxLength, MinimumLength = 10)]
        public string Description { get; set; } = "";

        [Required, StringLength(DataConstants.Restaurant.AddressMaxLength)]
        public string Address { get; set; } = "";

        [Required, StringLength(DataConstants.Restaurant.PhoneNumberMaxLength)]
        [RegularExpression(@"^\+?(?:[ -]*[0-9]){7,15}[ -]*$")]
        public string PhoneNumber { get; set; } = "";

        [Range(1, int.MaxValue)]
        public int DeliveryAreaId { get; set; }

        [Required, Range(typeof(decimal), "0", "99.99")]
        public decimal? DeliveryFee { get; set; }

        [StringLength(DataConstants.Restaurant.ImagePathMaxLength)]
        public string? ImageUrl { get; set; }
    }
}
