using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Core.Services.Restaurants
{
    public interface IRestaurantManagementService
    {
        Task<RestaurantManagementDetailsDto?> GetOwnedRestaurantAsync(string ownerId, int? restaurantId = null);

        Task<RestaurantOperationResultDto> SaveInformationAsync(string ownerId, int restaurantId, string rowVersion, RestaurantInformationDto data);

        Task<RestaurantOperationResultDto> SaveWeeklyScheduleAsync(string ownerId, int restaurantId, string rowVersion, IReadOnlyList<RestaurantWorkingDayDto> days);

        Task<RestaurantOperationResultDto> SaveDeliveryCoverageAsync(string ownerId, int restaurantId, string rowVersion, IReadOnlyList<int> districts);

        Task<RestaurantOperationResultDto> SaveAcceptancePreferenceAsync(string ownerId, int restaurantId, string rowVersion, bool accepting);
    }
}
