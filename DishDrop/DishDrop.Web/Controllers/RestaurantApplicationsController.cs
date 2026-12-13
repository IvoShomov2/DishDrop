using System.Security.Claims;
using DishDrop.Core.DTOs.Restaurants;
using DishDrop.Core.Services.Restaurants;
using DishDrop.Data;
using DishDrop.Web.Models.Restaurants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DishDrop.Web.Controllers
{
    [Authorize(Roles = RoleNames.Customer)]
    public class RestaurantApplicationsController : Controller
    {
        private readonly IRestaurantApplicationService applications;

        public RestaurantApplicationsController(IRestaurantApplicationService applications)
        {
            this.applications = applications;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }

            if (!await applications.CanApplyAsync(userId))
            {
                return Forbid();
            }
            var details = await applications.OwnAsync(userId);
            return View(await CreateApplicationViewModelAsync(details));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Form")] RestaurantApplicationFormModel form)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }

            if (!await applications.CanApplyAsync(userId))
            {
                return Forbid();
            }
            var details = await applications.OwnAsync(userId);

            if (!ModelState.IsValid)
            {
                var invalid = await CreateApplicationViewModelAsync(details);
                invalid.Form = form;
                return View("Index", invalid);
            }

            var application = new RestaurantApplicationInputDto
            {
                Name = form.Name,
                Description = form.Description,
                Address = form.Address,
                PhoneNumber = form.PhoneNumber,
                DeliveryAreaId = form.DeliveryAreaId,
                DeliveryFee = form.DeliveryFee
            };
            var result = await applications.SubmitApplicationAsync(userId, application);
            if (result.Succeeded)
            {
                TempData["ApplicationSuccess"] = "Кандидатурата е изпратена за преглед.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", result.Error!);
            var current = await applications.OwnAsync(userId);
            var model = await CreateApplicationViewModelAsync(current);
            model.Form = form;
            return View("Index", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resubmit(int id, string rowVersion, [Bind(Prefix = "Form")] RestaurantApplicationFormModel form)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }

            if (!await applications.CanApplyAsync(userId))
            {
                return Forbid();
            }
            var details = await applications.OwnAsync(userId);
            if (details == null || details.Id != id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var invalid = await CreateApplicationViewModelAsync(details);
                invalid.Form = form;
                return View("Index", invalid);
            }

            var application = new RestaurantApplicationInputDto
            {
                Name = form.Name,
                Description = form.Description,
                Address = form.Address,
                PhoneNumber = form.PhoneNumber,
                DeliveryAreaId = form.DeliveryAreaId,
                DeliveryFee = form.DeliveryFee
            };
            var result = await applications.ResubmitApplicationAsync(userId, id, rowVersion, application);
            if (result.Succeeded)
            {
                TempData["ApplicationSuccess"] = "Кандидатурата е изпратена за преглед.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", result.Error!);
            var current = await applications.OwnAsync(userId);
            var model = await CreateApplicationViewModelAsync(current);
            model.Form = form;
            return View("Index", model);
        }

        private async Task<RestaurantApplicationViewModel> CreateApplicationViewModelAsync(RestaurantApplicationDetailsDto? details)
        {
            var form = new RestaurantApplicationFormModel();
            if (details != null)
            {
                form.Name = details.Name;
                form.Description = details.Description;
                form.Address = details.Address;
                form.PhoneNumber = details.PhoneNumber;
                form.DeliveryAreaId = details.DeliveryAreaId;
                form.DeliveryFee = details.DeliveryFee;
            }
            var districts = await applications.DistrictsAsync();
            return new RestaurantApplicationViewModel
            {
                Details = details,
                Form = form,
                Districts = districts
            };
        }
    }
}
