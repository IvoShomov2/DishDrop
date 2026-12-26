using DishDrop.Core.DTOs.Catalog;
using DishDrop.Core.DTOs.Restaurants;
using DishDrop.Core.Services.Catalog;

namespace DishDrop.IntegrationTests
{
    internal class HomeDistrictCatalog : IPublicCatalogService
    {
        public Task<IReadOnlyList<DeliveryDistrictDto>> GetDistrictsAsync()
        {
            IReadOnlyList<DeliveryDistrictDto> districts = new List<DeliveryDistrictDto>
            {
                new DeliveryDistrictDto { Id = 1, Name = "Synthetic district" }
            };
            return Task.FromResult(districts);
        }

        public Task<DeliveryDistrictDto?> GetActiveDistrictAsync(int districtId)
        {
            throw new InvalidOperationException("This test catalog supplies only the home district choices.");
        }

        public Task<IReadOnlyList<CatalogRestaurantDto>> GetRestaurantsAsync(int districtId, string? search)
        {
            throw new InvalidOperationException("This test catalog supplies only the home district choices.");
        }

        public Task<CatalogMenuDto?> GetMenuAsync(int restaurantId, int districtId)
        {
            throw new InvalidOperationException("This test catalog supplies only the home district choices.");
        }
    }
}
