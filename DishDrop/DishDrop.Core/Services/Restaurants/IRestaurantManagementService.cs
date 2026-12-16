using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Core.Services.Restaurants
{
    // Use a fresh DI scope for each mutation; dispose the scope after a failed save.
    public interface IRestaurantManagementService
    {
        Task<RestaurantManagementDetailsDto?> GetOwnedRestaurantAsync(string ownerId, int? restaurantId = null);

        Task<RestaurantOperationResultDto> SaveInformationAsync(string ownerId, int restaurantId, string rowVersion, RestaurantInformationDto data);

        Task<RestaurantOperationResultDto> SaveWeeklyScheduleAsync(string ownerId, int restaurantId, IReadOnlyList<RestaurantWorkingDayDto> days);

        Task<RestaurantOperationResultDto> SaveDeliveryCoverageAsync(string ownerId, int restaurantId, IReadOnlyList<int> districts);

        Task<RestaurantOperationResultDto> SaveAcceptancePreferenceAsync(string ownerId, int restaurantId, string rowVersion, bool accepting);
    }
}
