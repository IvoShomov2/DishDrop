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
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (adminId == null)
            {
                return Challenge();
            }

            if (!await applications.CanReviewAsync(adminId))
            {
                return Forbid();
            }
            var list = await applications.ListAsync(adminId);
            return View(new RestaurantApplicationListViewModel
            {
                Applications = list
            });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (adminId == null)
            {
                return Challenge();
            }

            if (!await applications.CanReviewAsync(adminId))
            {
                return Forbid();
            }
            var details = await applications.AdminDetailsAsync(adminId, id);
            if (details == null)
            {
                return NotFound();
            }
            return View(new RestaurantReviewViewModel
            {
                Details = details,
                Review = new RestaurantReviewFormModel
                {
                    RowVersion = details.RowVersion
                }
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, [Bind(Prefix = "Review")] RestaurantReviewFormModel form)
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (adminId == null)
            {
                return Challenge();
            }

            var details = await applications.AdminDetailsAsync(adminId, id);
            if (details == null)
            {
                return NotFound();
            }
            if (ModelState.IsValid)
            {
                var result = await applications.ApproveApplicationAsync(adminId, id, form.RowVersion, form.Reason);
                if (result.Succeeded)
                {
                    TempData["ApplicationSuccess"] = "Кандидатурата е одобрена.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                ModelState.AddModelError("", result.Error!);
            }
            var current = await applications.AdminDetailsAsync(adminId, id);
            if (current == null)
            {
                return NotFound();
            }
            return View("Details", new RestaurantReviewViewModel
            {
                Details = current,
                Review = form
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, [Bind(Prefix = "Review")] RestaurantReviewFormModel form)
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (adminId == null)
            {
                return Challenge();
            }

            var details = await applications.AdminDetailsAsync(adminId, id);
            if (details == null)
            {
                return NotFound();
            }
            if (ModelState.IsValid)
            {
                var result = await applications.RejectApplicationAsync(adminId, id, form.RowVersion, form.Reason);
                if (result.Succeeded)
                {
                    TempData["ApplicationSuccess"] = "Кандидатурата е отхвърлена.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                ModelState.AddModelError("", result.Error!);
            }
            var current = await applications.AdminDetailsAsync(adminId, id);
            if (current == null)
            {
                return NotFound();
            }
            return View("Details", new RestaurantReviewViewModel
            {
                Details = current,
                Review = form
            });
        }
    }
}
