using System.Security.Claims;
using DishDrop.Core.Services.Accounts;
using DishDrop.Core.Services.Cart;
using DishDrop.Data;
using DishDrop.Web.Models.Cart;
using DishDrop.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DishDrop.Web.Controllers
{
    [Authorize(Roles = RoleNames.Customer)]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class CartController : Controller
    {
        private readonly ICartService carts;
        private readonly IAccountService accounts;
        private readonly BrowsingLocationService browsing;

        public CartController(ICartService carts, IAccountService accounts, BrowsingLocationService browsing)
        {
            this.carts = carts;
            this.accounts = accounts;
            this.browsing = browsing;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return Forbid();
            }

            var location = await browsing.GetAsync(HttpContext, TempData);
            var cart = await carts.GetCartAsync(userId, location?.DistrictId);
            if (cart == null)
            {
                return Forbid();
            }

            return View(new CartViewModel { Cart = cart, Location = location });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(AddDishFormModel form)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return Forbid();
            }
            if (!ModelState.IsValid)
            {
                TempData["CartError"] = "Select a valid dish and restaurant.";
                return RedirectToAction(nameof(Index));
            }

            var location = await browsing.GetAsync(HttpContext, TempData);
            var result = await carts.AddDishAsync(userId, form.DishId, form.RestaurantId, location?.DistrictId);
            if (result.RequiresReplacement)
            {
                return View("Replace", new CartReplacementViewModel
                {
                    Form = new CartReplacementFormModel
                    {
                        DishId = form.DishId,
                        RestaurantId = form.RestaurantId,
                        RowVersion = result.RowVersion!
                    },
                    CurrentRestaurantName = result.CurrentRestaurantName,
                    NewRestaurantName = result.NewRestaurantName
                });
            }
            if (result.Error != null)
            {
                TempData["CartError"] = result.Error;
                return RedirectToAction(nameof(Index));
            }

            TempData["CartSuccess"] = "Dish added to your cart.";
            return RedirectToAction("Menu", "RestaurantCatalog", new { id = form.RestaurantId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Replace(CartReplacementFormModel form)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return Forbid();
            }
            if (!ModelState.IsValid)
            {
                TempData["CartError"] = "The replacement could not be confirmed. Review your cart.";
                return RedirectToAction(nameof(Index));
            }

            var location = await browsing.GetAsync(HttpContext, TempData);
            var error = await carts.ReplaceCartAsync(userId, form.DishId, form.RestaurantId, location?.DistrictId, form.RowVersion);
            if (error != null)
            {
                TempData["CartError"] = error;
                return RedirectToAction(nameof(Index));
            }

            TempData["CartSuccess"] = "Your cart was replaced with the selected dish.";
            return RedirectToAction("Menu", "RestaurantCatalog", new { id = form.RestaurantId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(CartQuantityFormModel form)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return Forbid();
            }
            if (!ModelState.IsValid)
            {
                TempData["CartError"] = "Enter a valid quantity between 1 and 99.";
                return RedirectToAction(nameof(Index));
            }

            var location = await browsing.GetAsync(HttpContext, TempData);
            var error = await carts.UpdateQuantityAsync(userId, form.ItemId, form.Quantity, location?.DistrictId, form.RowVersion);
            if (error != null)
            {
                TempData["CartError"] = error;
            }
            else
            {
                TempData["CartSuccess"] = "Quantity updated.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int itemId, string rowVersion)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return Forbid();
            }
            if (!ModelState.IsValid || itemId <= 0 || string.IsNullOrEmpty(rowVersion))
            {
                TempData["CartError"] = "Select a valid cart item.";
                return RedirectToAction(nameof(Index));
            }

            var error = await carts.RemoveItemAsync(userId, itemId, rowVersion);
            if (error != null)
            {
                TempData["CartError"] = error;
            }
            else
            {
                TempData["CartSuccess"] = "Dish removed from your cart.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> ConfirmClear()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }

            var cart = await carts.GetCartAsync(userId, null);
            if (cart == null)
            {
                return Forbid();
            }
            if (cart.Items.Count == 0)
            {
                return RedirectToAction(nameof(Index));
            }

            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Clear(string rowVersion)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return Forbid();
            }
            if (!ModelState.IsValid || string.IsNullOrEmpty(rowVersion))
            {
                TempData["CartError"] = "The cart could not be cleared. Review it and try again.";
                return RedirectToAction(nameof(Index));
            }

            var error = await carts.ClearCartAsync(userId, rowVersion);
            if (error != null)
            {
                TempData["CartError"] = error;
            }
            else
            {
                TempData["CartSuccess"] = "Your cart has been cleared.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
