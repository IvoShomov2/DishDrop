using System.Security.Claims;
using DishDrop.Core.Services.Restaurants;
using DishDrop.Data;
using DishDrop.Data.Enums;
using DishDrop.Web.Models.Restaurants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DishDrop.Web.Controllers
{
    [Authorize(Roles = RoleNames.Customer)]
    public sealed class RestaurantApplicationsController : Controller
    {
        private readonly IRestaurantApplicationService applications;

        public RestaurantApplicationsController(IRestaurantApplicationService applications)
        {
            this.applications = applications;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!await applications.CanApplyAsync(UserId))
            {
                return Forbid();
            }
            var details = await applications.OwnAsync(UserId);
            return View(await ModelAsync(details));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> Create([Bind(Prefix = "Form")] RestaurantApplicationFormModel form)
        {
            return SubmitAsync(form, null, null);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> Resubmit(int id, string rowVersion, [Bind(Prefix = "Form")] RestaurantApplicationFormModel form)
        {
            return SubmitAsync(form, id, rowVersion);
        }

        private async Task<IActionResult> SubmitAsync(RestaurantApplicationFormModel form, int? id, string? version)
        {
            if (!await applications.CanApplyAsync(UserId))
            {
                return Forbid();
            }
            var details = await applications.OwnAsync(UserId);
            if (id.HasValue && (details == null || details.Id != id))
            {
                return NotFound();
            }
            if (!ModelState.IsValid)
            {
                var invalid = await ModelAsync(details);
                invalid.Form = form;
                return View("Index", invalid);
            }
            var result = await applications.SubmitAsync(UserId, new RestaurantApplicationData
            {
                Name = form.Name,
                Description = form.Description,
                Address = form.Address,
                PhoneNumber = form.PhoneNumber,
                DeliveryAreaId = form.DeliveryAreaId,
                DeliveryFee = form.DeliveryFee
            }, id, version);
            if (result.Succeeded)
            {
                TempData["ApplicationSuccess"] = "Кандидатурата е изпратена за преглед.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", result.Error!);
            // Reload the authoritative state; a failed stale command never replaces it.
            var model = await ModelAsync(await applications.OwnAsync(UserId));
            model.Form = form;
            return View("Index", model);
        }

        private async Task<RestaurantApplicationViewModel> ModelAsync(ApplicationDetails? details)
        {
            return new RestaurantApplicationViewModel
            {
                Details = details,
                Districts = await applications.DistrictsAsync(),
                Form = details == null ? new RestaurantApplicationFormModel() : new RestaurantApplicationFormModel
                {
                    Name = details.Name,
                    Description = details.Description,
                    Address = details.Address,
                    PhoneNumber = details.PhoneNumber,
                    DeliveryAreaId = details.DeliveryAreaId,
                    DeliveryFee = details.DeliveryFee
                }
            };
        }
    }
}
