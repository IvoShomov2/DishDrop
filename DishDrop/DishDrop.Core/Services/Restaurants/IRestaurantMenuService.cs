using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Core.Services.Restaurants
{
    public interface IRestaurantMenuService
    {
        Task<RestaurantMenuDto?> GetMenuAsync(string ownerId);
        Task<RestaurantOperationResultDto> CreateCategoryAsync(string ownerId, string restaurantVersion, MenuCategoryInputDto input);
        Task<RestaurantOperationResultDto> EditCategoryAsync(string ownerId, int id, string restaurantVersion, MenuCategoryInputDto input);
        Task<RestaurantOperationResultDto> DeleteCategoryAsync(string ownerId, int id, string restaurantVersion);
        Task<RestaurantOperationResultDto> CreateDishAsync(string ownerId, DishInputDto input);
        Task<RestaurantOperationResultDto> EditDishAsync(string ownerId, int id, string rowVersion, DishInputDto input);
        Task<RestaurantOperationResultDto> DeleteDishAsync(string ownerId, int id, string rowVersion);
        Task<RestaurantOperationResultDto> DeactivateDishAsync(string ownerId, int id, string rowVersion);
    }
}
