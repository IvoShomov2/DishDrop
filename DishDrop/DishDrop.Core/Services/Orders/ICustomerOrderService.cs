using DishDrop.Core.DTOs.Orders;

namespace DishDrop.Core.Services.Orders
{
    public interface ICustomerOrderService
    {
        Task<List<OrderSummaryDto>?> GetOrdersAsync(string userId);
        Task<OrderDetailsDto?> GetDetailsAsync(string userId, int id);
        Task<string?> CancelAsync(string userId, int id, string reason, string rowVersion);
    }
}
