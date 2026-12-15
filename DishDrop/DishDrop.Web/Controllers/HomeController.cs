using System.Security.Claims;
using DishDrop.Core.Services.Restaurants;
using DishDrop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace DishDrop.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IRestaurantApplicationService applications;

        public HomeController(IRestaurantApplicationService applications)
        {
            this.applications = applications;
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
                }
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
