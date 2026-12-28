using DishDrop.Core.DTOs.Cart;
using DishDrop.Web.Models.Catalog;

namespace DishDrop.Web.Models.Cart
{
    public class CartViewModel
    {
        public CartDto Cart { get; set; } = new CartDto();
        public BrowsingLocationViewModel? Location { get; set; }
    }
}
