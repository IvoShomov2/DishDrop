using System.Security.Claims;
using DishDrop.Core.Services.Restaurants;
using Microsoft.AspNetCore.Mvc;

namespace DishDrop.Web.ViewComponents
{
    public class OwnerMenuNavigationViewComponent : ViewComponent
    {
        private readonly IRestaurantManagementService restaurants;

        public OwnerMenuNavigationViewComponent(IRestaurantManagementService restaurants)
        {
            this.restaurants = restaurants;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var ownerId = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Content("");
            }
            var restaurant = await restaurants.GetOwnedRestaurantAsync(ownerId);
            if (restaurant == null)
            {
                return Content("");
            }
            return View();
        }
    }
}
