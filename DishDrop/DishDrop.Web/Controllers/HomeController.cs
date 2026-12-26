using System.Security.Claims;
using DishDrop.Core.Services.Restaurants;
using DishDrop.Core.Services.Catalog;
using DishDrop.Core.Services.Accounts;
using Microsoft.AspNetCore.Mvc.Rendering;
using DishDrop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace DishDrop.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IRestaurantApplicationService applications;
        private readonly IPublicCatalogService catalog;
        private readonly IAccountService accounts;

        public HomeController(IRestaurantApplicationService applications, IPublicCatalogService catalog, IAccountService accounts)
        {
            this.applications = applications;
            this.catalog = catalog;
            this.accounts = accounts;
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Index()
        {
            var model = new HomeViewModel();
            if (User.Identity?.IsAuthenticated != true)
            {
                model.ShowRestaurantApplication = true;
            }
            else
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (userId != null)
                {
                    model.ShowRestaurantApplication = await applications.CanApplyAsync(userId);
                    model.Location.CanUseSavedAddresses = await accounts.IsEligibleCustomerAsync(userId);
                }
            }
            var districts = await catalog.GetDistrictsAsync();
            foreach (var district in districts)
            {
                model.Location.Districts.Add(new SelectListItem(district.Name, district.Id.ToString()));
            }
            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
