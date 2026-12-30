using DishDrop.Core.DTOs.Orders;

namespace DishDrop.Core.Services.Orders
{
    public interface IRestaurantOrderService
    {
        Task<RestaurantOrderListDto?> GetOrdersAsync(string ownerId);
        Task<RestaurantOrderDetailsDto?> GetDetailsAsync(string ownerId, int id);
        Task<string?> AcceptAsync(string ownerId, int id, string rowVersion);
        Task<string?> RejectAsync(string ownerId, int id, string reason, string rowVersion);
        Task<string?> StartPreparingAsync(string ownerId, int id, string rowVersion);
        Task<string?> MarkReadyAsync(string ownerId, int id, string rowVersion);
    }
}
