using System.Security.Claims;
using DishDrop.Core.Services.Cart;
using Microsoft.AspNetCore.Mvc;

namespace DishDrop.Web.ViewComponents
{
    public class CartNavigationViewComponent : ViewComponent
    {
        private readonly ICartService carts;

        public CartNavigationViewComponent(ICartService carts)
        {
            this.carts = carts;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Content("");
            }

            var count = await carts.GetItemCountAsync(userId);
            if (!count.HasValue)
            {
                return Content("");
            }

            return View(count.Value);
        }
    }
}
