using DishDrop.Data.Enums;

namespace DishDrop.Core.DTOs.Restaurants
{
    public class RestaurantApplicationHistoryDto
    {
        public ApprovalStatus Status { get; set; }

        public DateTime AtUtc { get; set; }

        public string Reason { get; set; } = "";
    }
}
