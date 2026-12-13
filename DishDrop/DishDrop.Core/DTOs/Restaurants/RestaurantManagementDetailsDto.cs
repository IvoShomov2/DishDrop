using System.ComponentModel.DataAnnotations;
using DishDrop.Data;

namespace DishDrop.Core.DTOs.Restaurants
{
    public class RestaurantManagementDetailsDto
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

        public string? DisplayImageUrl { get; set; }

        public int Id { get; set; }

        public string RowVersion { get; set; } = "";

        public string District { get; set; } = "";

        public bool IsAdministrativelyActive { get; set; }

        public bool IsAcceptingOrders { get; set; }

        public IReadOnlyList<RestaurantWorkingDayDto> Week { get; set; } = Array.Empty<RestaurantWorkingDayDto>();

        public IReadOnlyList<RestaurantCoverageDistrictDto> Districts { get; set; } = Array.Empty<RestaurantCoverageDistrictDto>();
    }
}
