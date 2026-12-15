using DishDrop.Core.DTOs.Catalog;
using DishDrop.Core.DTOs.Restaurants;

namespace DishDrop.Core.Services.Catalog
{
    public interface IPublicCatalogService
    {
        Task<IReadOnlyList<DeliveryDistrictDto>> GetDistrictsAsync();
        Task<DeliveryDistrictDto?> GetActiveDistrictAsync(int districtId);
        Task<IReadOnlyList<CatalogRestaurantDto>> GetRestaurantsAsync(int districtId, string? search);
        Task<CatalogMenuDto?> GetMenuAsync(int restaurantId, int districtId);
    }
}
