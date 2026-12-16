using DishDrop.Data.Enums;

namespace DishDrop.Core.DTOs.Restaurants
{
    public class RestaurantApplicationDetailsDto
    {
        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public string Address { get; set; } = "";

        public string PhoneNumber { get; set; } = "";

        public int DeliveryAreaId { get; set; }

        public decimal? DeliveryFee { get; set; }

        public int Id { get; set; }

        public ApprovalStatus Status { get; set; }

        public string RowVersion { get; set; } = "";

        public string District { get; set; } = "";

        public string? RejectionReason { get; set; }

        public IReadOnlyList<RestaurantApplicationHistoryDto> History { get; set; } = Array.Empty<RestaurantApplicationHistoryDto>();
    }
}
