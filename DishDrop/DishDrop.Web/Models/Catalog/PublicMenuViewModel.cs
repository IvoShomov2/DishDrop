using DishDrop.Core.DTOs.Catalog;
using DishDrop.Core.DTOs.Cart;

namespace DishDrop.Web.Models.Catalog
{
    public class PublicMenuViewModel
    {
        public BrowsingLocationViewModel Location { get; set; } = new BrowsingLocationViewModel();

        public CatalogMenuDto Menu { get; set; } = new CatalogMenuDto();

        public CartDto? Cart { get; set; }
    }
}
