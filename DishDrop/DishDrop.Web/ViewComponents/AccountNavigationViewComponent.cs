using System.Security.Claims;
using DishDrop.Core.Services.Cart;
using DishDrop.Data;
using Microsoft.AspNetCore.Mvc;

namespace DishDrop.Web.ViewComponents
{
    public class AccountNavigationViewComponent : ViewComponent
    {
        private readonly ICartService carts;

        public AccountNavigationViewComponent(ICartService carts)
        {
            this.carts = carts;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            int? count = null;
            var user = HttpContext.User;
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId != null && user.IsInRole(RoleNames.Customer) && !user.IsInRole(RoleNames.Admin))
            {
                count = await carts.GetItemCountAsync(userId);
            }

            return View("Default", count);
        }
    }
}
