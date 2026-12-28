using DishDrop.Core.DTOs.Cart;

namespace DishDrop.Core.Services.Cart
{
    public interface ICartService
    {
        Task<CartDto?> GetCartAsync(string userId, int? districtId);

        Task<int?> GetItemCountAsync(string userId);

        Task<CartChangeResultDto> AddDishAsync(string userId, int dishId, int restaurantId, int? districtId);

        Task<string?> ReplaceCartAsync(string userId, int dishId, int restaurantId, int? districtId, string rowVersion);

        Task<string?> UpdateQuantityAsync(string userId, int itemId, int quantity, int? districtId, string rowVersion);

        Task<string?> RemoveItemAsync(string userId, int itemId, string rowVersion);

        Task<string?> ClearCartAsync(string userId, string rowVersion);
    }
}
