namespace DishDrop.Core.DTOs.Restaurants
{
    public class RestaurantManagementDetailsDto
    {
        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public string Address { get; set; } = "";

        public string PhoneNumber { get; set; } = "";

        public int DeliveryAreaId { get; set; }

        public decimal? DeliveryFee { get; set; }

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
