using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Core.Services.Restaurants
{
    // Use a fresh DI scope for each mutation; dispose the scope after a failed save.
    public interface IRestaurantApplicationService
    {
        Task<IReadOnlyList<DeliveryDistrictDto>> DistrictsAsync();

        Task<bool> CanApplyAsync(string userId);

        Task<bool> CanReviewAsync(string userId);

        Task<RestaurantApplicationDetailsDto?> OwnAsync(string userId);

        Task<RestaurantApplicationDetailsDto?> AdminDetailsAsync(string adminId, int id);

        Task<IReadOnlyList<RestaurantApplicationDetailsDto>> ListAsync(string adminId);

        Task<RestaurantOperationResultDto> SubmitApplicationAsync(string userId, RestaurantApplicationInputDto data);

        Task<RestaurantOperationResultDto> ResubmitApplicationAsync(string userId, int id, string rowVersion, RestaurantApplicationInputDto data);

        Task<RestaurantOperationResultDto> ApproveApplicationAsync(string adminId, int id, string rowVersion, string? reason);

        Task<RestaurantOperationResultDto> RejectApplicationAsync(string adminId, int id, string rowVersion, string? reason);
    }
}
