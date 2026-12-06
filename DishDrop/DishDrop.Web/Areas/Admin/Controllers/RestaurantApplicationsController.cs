using System.Security.Claims;
using DishDrop.Core.Services.Restaurants;
using DishDrop.Data;
using DishDrop.Web.Models.Restaurants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DishDrop.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = RoleNames.Admin)]
    public sealed class RestaurantApplicationsController : Controller
    {
        private readonly IRestaurantApplicationService applications;

        public RestaurantApplicationsController(IRestaurantApplicationService applications)
        {
            this.applications = applications;
        }

        private string ActorId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!await applications.CanReviewAsync(ActorId))
            {
                return Forbid();
            }
            return View(new RestaurantApplicationListViewModel { Applications = await applications.ListAsync(ActorId) });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (!await applications.CanReviewAsync(ActorId))
            {
                return Forbid();
            }
            var details = await applications.AdminDetailsAsync(ActorId, id);
            return details == null ? NotFound() : View(new RestaurantReviewViewModel
            {
                Details = details,
                Review = new RestaurantReviewFormModel { RowVersion = details.RowVersion }
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> Approve(int id, [Bind(Prefix = "Review")] RestaurantReviewFormModel form)
        {
            return ReviewAsync(id, form, true);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> Reject(int id, [Bind(Prefix = "Review")] RestaurantReviewFormModel form)
        {
            return ReviewAsync(id, form, false);
        }

        private async Task<IActionResult> ReviewAsync(int id, RestaurantReviewFormModel form, bool approve)
        {
            var details = await applications.AdminDetailsAsync(ActorId, id);
            if (details == null)
            {
                return NotFound();
            }
            if (ModelState.IsValid)
            {
                var result = await applications.ReviewAsync(ActorId, id, form.RowVersion, approve, form.Reason);
                if (result.Succeeded)
                {
                    TempData["ApplicationSuccess"] = approve ? "Кандидатурата е одобрена." : "Кандидатурата е отхвърлена.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                ModelState.AddModelError("", result.Error!);
            }
            details = await applications.AdminDetailsAsync(ActorId, id);
            return View("Details", new RestaurantReviewViewModel { Details = details!, Review = form });
        }
    }
}
