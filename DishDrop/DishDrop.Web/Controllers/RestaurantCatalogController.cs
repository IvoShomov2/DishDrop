using DishDrop.Core.Services.Catalog;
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
        private readonly IPublicCatalogService catalog;

        public RestaurantCatalogController(IPublicCatalogService catalog)
        {
            this.catalog = catalog;
        }

        [HttpGet("Location")]
        public async Task<IActionResult> Location()
        {
            var location = await GetBrowsingLocationAsync();
            var form = new DeliveryLocationFormModel();
            if (location != null)
            {
                form.StreetAddress = location.StreetAddress;
                form.DistrictId = location.DistrictId;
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
                ModelState.AddModelError(nameof(form.DistrictId), "Изберете действащ район на София от списъка.");
            }
            if (!ModelState.IsValid)
            {
                await PopulateDistrictsAsync(form);
                return View(form);
            }
            await HttpContext.Session.LoadAsync();
            HttpContext.Session.SetString(StreetKey, form.StreetAddress);
            HttpContext.Session.SetInt32(DistrictKey, form.DistrictId);
            await HttpContext.Session.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(string? search)
        {
            var location = await GetBrowsingLocationAsync();
            if (location == null)
            {
                TempData["LocationMessage"] = "Изберете адрес и район. Предишният избор може да е изтекъл или районът вече да не е активен.";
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
            var location = await GetBrowsingLocationAsync();
            if (location == null)
            {
                TempData["LocationMessage"] = "Изберете адрес и район, за да разгледате ресторантите, които доставят до вас.";
                return RedirectToAction(nameof(Location));
            }
            var menu = await catalog.GetMenuAsync(id, location.DistrictId);
            if (menu == null)
            {
                Response.StatusCode = StatusCodes.Status404NotFound;
                return View("Unavailable", location);
            }
            return View(new PublicMenuViewModel { Location = location, Menu = menu });
        }

        private async Task<BrowsingLocationViewModel?> GetBrowsingLocationAsync()
        {
            await HttpContext.Session.LoadAsync();
            var street = HttpContext.Session.GetString(StreetKey);
            var districtId = HttpContext.Session.GetInt32(DistrictKey);
            if (street == null || street != street.Trim() || street.Length < 5 || street.Length > 200 || !districtId.HasValue)
            {
                HttpContext.Session.Remove(StreetKey);
                HttpContext.Session.Remove(DistrictKey);
                return null;
            }
            var district = await catalog.GetActiveDistrictAsync(districtId.Value);
            if (district == null)
            {
                HttpContext.Session.Remove(StreetKey);
                HttpContext.Session.Remove(DistrictKey);
                return null;
            }
            return new BrowsingLocationViewModel
            {
                StreetAddress = street,
                DistrictId = district.Id,
                DistrictName = district.Name
            };
        }

        private async Task PopulateDistrictsAsync(DeliveryLocationFormModel form)
        {
            form.Districts.Clear();
            var districts = await catalog.GetDistrictsAsync();
            foreach (var district in districts)
            {
                form.Districts.Add(new SelectListItem(district.Name, district.Id.ToString()));
            }
        }
    }
}
