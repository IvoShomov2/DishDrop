using System.Security.Claims;
using DishDrop.Core.Services.Accounts;
using DishDrop.Core.Services.Catalog;
using DishDrop.Core.Services.Cart;
using DishDrop.Web.Services;
using DishDrop.Data;
using Microsoft.AspNetCore.Authorization;
using DishDrop.Web.Models.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DishDrop.Web.Controllers
{
    [Route("Restaurants")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class RestaurantCatalogController : Controller
    {
        private const string StreetKey = "Browsing.Street";
        private const string DistrictKey = "Browsing.District";
        private const string SavedAddressKey = "Browsing.SavedAddressId";
        private const string UserKey = "Browsing.User";
        private readonly IPublicCatalogService catalog;
        private readonly ICustomerAddressService addresses;
        private readonly IAccountService accounts;
        private readonly ICartService carts;
        private readonly BrowsingLocationService browsing;

        public RestaurantCatalogController(IPublicCatalogService catalog, ICustomerAddressService addresses, IAccountService accounts, ICartService carts, BrowsingLocationService browsing)
        {
            this.catalog = catalog;
            this.addresses = addresses;
            this.accounts = accounts;
            this.carts = carts;
            this.browsing = browsing;
        }

        [HttpGet("Location")]
        public async Task<IActionResult> Location()
        {
            var location = await browsing.GetAsync(HttpContext, TempData);
            var form = new DeliveryLocationFormModel();
            if (location != null)
            {
                form.StreetAddress = location.StreetAddress;
                form.DistrictId = location.DistrictId;
                form.SelectedSavedAddressId = HttpContext.Session.GetInt32(SavedAddressKey);
            }
            await PopulateDistrictsAsync(form);
            return View(form);
        }

        [HttpPost("Location")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Location(DeliveryLocationFormModel form)
        {
            form.StreetAddress = form.StreetAddress?.Trim() ?? "";
            ModelState.Remove(nameof(form.StreetAddress));
            TryValidateModel(form);
            var district = await catalog.GetActiveDistrictAsync(form.DistrictId);
            if (district == null)
            {
                ModelState.AddModelError(nameof(form.DistrictId), "Choose an active Sofia district from the list.");
            }
            if (!ModelState.IsValid)
            {
                await PopulateDistrictsAsync(form);
                return View(form);
            }
            await HttpContext.Session.LoadAsync();
            HttpContext.Session.Remove(SavedAddressKey);
            HttpContext.Session.SetString(UserKey, User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "");
            HttpContext.Session.SetString(StreetKey, form.StreetAddress);
            HttpContext.Session.SetInt32(DistrictKey, form.DistrictId);
            await HttpContext.Session.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Location/Saved")]
        [Authorize(Roles = RoleNames.Customer)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SelectSaved(int id)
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
            var address = await addresses.GetAddressAsync(userId, id);
            if (address == null || !address.IsDistrictActive)
            {
                return NotFound();
            }
            await HttpContext.Session.LoadAsync();
            HttpContext.Session.SetString(UserKey, userId);
            HttpContext.Session.SetInt32(SavedAddressKey, address.Id);
            HttpContext.Session.SetString(StreetKey, address.StreetAddress);
            HttpContext.Session.SetInt32(DistrictKey, address.DeliveryAreaId);
            await HttpContext.Session.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(string? search)
        {
            var location = await browsing.GetAsync(HttpContext, TempData);
            if (location == null)
            {
                return RedirectToAction(nameof(Location));
            }
            var restaurants = await catalog.GetRestaurantsAsync(location.DistrictId, search);
            return View(new RestaurantCatalogViewModel
            {
                Location = location,
                Search = search?.Trim(),
                Restaurants = restaurants
            });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Menu(int id)
        {
            var location = await browsing.GetAsync(HttpContext, TempData);
            if (location == null)
            {
                return RedirectToAction(nameof(Location));
            }
            var menu = await catalog.GetMenuAsync(id, location.DistrictId);
            if (menu == null)
            {
                Response.StatusCode = StatusCodes.Status404NotFound;
                return View("Unavailable", location);
            }
            var model = new PublicMenuViewModel { Location = location, Menu = menu };
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId != null && User.IsInRole(RoleNames.Customer) && !User.IsInRole(RoleNames.Admin))
            {
                model.Cart = await carts.GetCartAsync(userId, location.DistrictId);
            }
            return View(model);
        }

        private async Task PopulateDistrictsAsync(DeliveryLocationFormModel form)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId != null && await accounts.IsEligibleCustomerAsync(userId))
            {
                form.CanUseSavedAddresses = true;
                form.SavedAddresses = await addresses.GetAddressesAsync(userId);
            }
            form.Districts.Clear();
            var districts = await catalog.GetDistrictsAsync();
            foreach (var district in districts)
            {
                form.Districts.Add(new SelectListItem(district.Name, district.Id.ToString()));
            }
        }
    }
}
