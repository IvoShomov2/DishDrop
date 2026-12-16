using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Core.Services.Restaurants
{
    // Use a fresh DI scope for each mutation; dispose the scope after a failed save.
    public interface IRestaurantMenuService
    {
        Task<RestaurantMenuDto?> GetMenuAsync(string ownerId);
        Task<RestaurantOperationResultDto> CreateCategoryAsync(string ownerId, MenuCategoryInputDto input);
        Task<RestaurantOperationResultDto> EditCategoryAsync(string ownerId, int id, MenuCategoryInputDto input);
        Task<RestaurantOperationResultDto> DeleteCategoryAsync(string ownerId, int id);
        Task<RestaurantOperationResultDto> CreateDishAsync(string ownerId, DishInputDto input);
        Task<RestaurantOperationResultDto> EditDishAsync(string ownerId, int id, string rowVersion, DishInputDto input);
        Task<RestaurantOperationResultDto> DeleteDishAsync(string ownerId, int id, string rowVersion);
        Task<RestaurantOperationResultDto> DeactivateDishAsync(string ownerId, int id, string rowVersion);
    }
}
