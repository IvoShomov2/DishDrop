using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantManagementViewModel
    {
        public RestaurantManagementDetailsDto Details { get; set; } = null!;

        public RestaurantInformationFormModel Information { get; set; } = new RestaurantInformationFormModel();

        public RestaurantScheduleFormModel Schedule { get; set; } = new RestaurantScheduleFormModel();

        public RestaurantCoverageFormModel Coverage { get; set; } = new RestaurantCoverageFormModel();

        public RestaurantAcceptanceFormModel Acceptance { get; set; } = new RestaurantAcceptanceFormModel();
    }
}
