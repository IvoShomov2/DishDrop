using DishDrop.Core.DTOs.Catalog;

namespace DishDrop.Web.Models.Catalog
{
    public class RestaurantCatalogViewModel
    {
        public BrowsingLocationViewModel Location { get; set; } = new BrowsingLocationViewModel();

        public string? Search { get; set; }

        public IReadOnlyList<CatalogRestaurantDto> Restaurants { get; set; } = new List<CatalogRestaurantDto>();
    }
}
