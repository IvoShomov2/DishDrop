using DishDrop.Core.DTOs.Restaurants;
using System.Security.Claims;
using DishDrop.Core.Services.Restaurants;
using DishDrop.Data;
using DishDrop.Web.Models.Restaurants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DishDrop.Web.Controllers
{
    [Authorize(Roles = RoleNames.Restaurant)]
    [Route("MyRestaurant")]
    public class MyRestaurantController : Controller
    {
        private readonly IRestaurantManagementService restaurants;

        public MyRestaurantController(IRestaurantManagementService restaurants)
        {
            this.restaurants = restaurants;
        }

        [HttpGet("")]
        [HttpGet("Index/{id:int?}")]
        public async Task<IActionResult> Index(int? id)
        {
            return await ShowManagementAsync(id);
        }

        [HttpGet("Information")]
        public async Task<IActionResult> Information()
        {
            return await ShowManagementAsync();
        }

        [HttpGet("Schedule")]
        public async Task<IActionResult> Schedule()
        {
            return await ShowManagementAsync();
        }

        [HttpGet("Coverage")]
        public async Task<IActionResult> Coverage()
        {
            return await ShowManagementAsync();
        }

        [HttpGet("Acceptance")]
        public async Task<IActionResult> Acceptance()
        {
            return await ShowManagementAsync();
        }

        private async Task<IActionResult> ShowManagementAsync(int? id = null)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }

            var details = await restaurants.GetOwnedRestaurantAsync(ownerId);
            if (details == null)
            {
                return Forbid();
            }

            if (id.HasValue && id != details.Id)
            {
                return NotFound();
            }

            return View("Index", CreateManagementViewModel(details));
        }

        [HttpPost("Information")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Information([Bind(Prefix = "Information")] RestaurantInformationFormModel form)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }

            var details = await restaurants.GetOwnedRestaurantAsync(ownerId);
            if (details == null)
            {
                return Forbid();
            }

            if (details.Id != form.RestaurantId)
            {
                return NotFound();
            }

            form.Name = form.Name?.Trim() ?? "";
            form.Description = form.Description?.Trim() ?? "";
            form.Address = form.Address?.Trim() ?? "";
            form.PhoneNumber = form.PhoneNumber?.Trim() ?? "";
            form.ImageUrl = form.ImageUrl?.Trim();

            // Revalidate normalized text only; retain decimal/ID binding errors and attempted values.
            ModelState.Remove("Information.Name");
            ModelState.Remove("Information.Description");
            ModelState.Remove("Information.Address");
            ModelState.Remove("Information.PhoneNumber");
            ModelState.Remove("Information.ImageUrl");
            TryValidateModel(form, "Information");
            if (ModelState.IsValid)
            {
                var information = new RestaurantInformationDto
                {
                    Name = form.Name,
                    Description = form.Description,
                    Address = form.Address,
                    PhoneNumber = form.PhoneNumber,
                    DeliveryAreaId = form.DeliveryAreaId,
                    DeliveryFee = form.DeliveryFee,
                    ImageUrl = form.ImageUrl
                };
                var result = await restaurants.SaveInformationAsync(ownerId, form.RestaurantId, form.RowVersion, information);
                if (result.Succeeded)
                {
                    TempData["RestaurantSuccess"] = "Changes saved.";
                    return RedirectToAction(nameof(Information));
                }

                ModelState.AddModelError("", result.Error!);
            }

            var current = await restaurants.GetOwnedRestaurantAsync(ownerId);
            if (current == null)
            {
                return Forbid();
            }

            var model = CreateManagementViewModel(current);
            model.Information = form;
            return View("Index", model);
        }

        [HttpPost("Schedule")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Schedule([Bind(Prefix = "Schedule")] RestaurantScheduleFormModel form)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }

            var details = await restaurants.GetOwnedRestaurantAsync(ownerId);
            if (details == null)
            {
                return Forbid();
            }

            if (details.Id != form.RestaurantId)
            {
                return NotFound();
            }

            for (var index = 0; index < form.Days.Count; index++)
            {
                var day = form.Days[index];
                var prefix = $"Schedule.Days[{index}]";
                if (day.DayOff)
                {
                    // Time values, including binding errors, have no meaning for a day off.
                    day.OpensAt = null;
                    day.ClosesAt = null;
                    ModelState.Remove(prefix + ".OpensAt");
                    ModelState.Remove(prefix + ".ClosesAt");
                    continue;
                }

                if (!day.OpensAt.HasValue)
                {
                    if (!ModelState.TryGetValue(prefix + ".OpensAt", out var openingState) || openingState.Errors.Count == 0)
                    {
                        ModelState.AddModelError(prefix + ".OpensAt", "Enter an opening time.");
                    }
                }
                if (!day.ClosesAt.HasValue)
                {
                    if (!ModelState.TryGetValue(prefix + ".ClosesAt", out var closingState) || closingState.Errors.Count == 0)
                    {
                        ModelState.AddModelError(prefix + ".ClosesAt", "Enter a closing time.");
                    }
                }
                // Preserve the form's existing 60-second step without depending on browser validation.
                if (day.OpensAt.HasValue && day.OpensAt.Value.Ticks % TimeSpan.TicksPerMinute != 0)
                {
                    ModelState.AddModelError(prefix + ".OpensAt", "Enter a time to the nearest minute.");
                }
                if (day.ClosesAt.HasValue && day.ClosesAt.Value.Ticks % TimeSpan.TicksPerMinute != 0)
                {
                    ModelState.AddModelError(prefix + ".ClosesAt", "Enter a time to the nearest minute.");
                }
                if (day.OpensAt.HasValue && day.ClosesAt.HasValue && day.OpensAt >= day.ClosesAt)
                {
                    ModelState.AddModelError(prefix + ".ClosesAt", "Opening must precede closing.");
                }
            }

            if (ModelState.IsValid)
            {
                var days = new List<RestaurantWorkingDayDto>();
                foreach (var day in form.Days)
                {
                    days.Add(new RestaurantWorkingDayDto
                    {
                        Day = day.Day,
                        DayOff = day.DayOff,
                        OpensAt = day.OpensAt,
                        ClosesAt = day.ClosesAt
                    });
                }

                var result = await restaurants.SaveWeeklyScheduleAsync(ownerId, form.RestaurantId, days);
                if (result.Succeeded)
                {
                    TempData["RestaurantSuccess"] = "Changes saved.";
                    return RedirectToAction(nameof(Schedule));
                }

                ModelState.AddModelError("", result.Error!);
            }

            var current = await restaurants.GetOwnedRestaurantAsync(ownerId);
            if (current == null)
            {
                return Forbid();
            }

            var model = CreateManagementViewModel(current);
            model.Schedule = form;
            return View("Index", model);
        }

        [HttpPost("Coverage")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Coverage([Bind(Prefix = "Coverage")] RestaurantCoverageFormModel form)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }

            var details = await restaurants.GetOwnedRestaurantAsync(ownerId);
            if (details == null)
            {
                return Forbid();
            }

            if (details.Id != form.RestaurantId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var result = await restaurants.SaveDeliveryCoverageAsync(ownerId, form.RestaurantId, form.DistrictIds);
                if (result.Succeeded)
                {
                    TempData["RestaurantSuccess"] = "Changes saved.";
                    return RedirectToAction(nameof(Coverage));
                }

                ModelState.AddModelError("", result.Error!);
            }

            var current = await restaurants.GetOwnedRestaurantAsync(ownerId);
            if (current == null)
            {
                return Forbid();
            }

            var model = CreateManagementViewModel(current);
            model.Coverage = form;
            return View("Index", model);
        }

        [HttpPost("Acceptance")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Acceptance([Bind(Prefix = "Acceptance")] RestaurantAcceptanceFormModel form)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }

            var details = await restaurants.GetOwnedRestaurantAsync(ownerId);
            if (details == null)
            {
                return Forbid();
            }

            if (details.Id != form.RestaurantId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var result = await restaurants.SaveAcceptancePreferenceAsync(ownerId, form.RestaurantId, form.RowVersion, form.IsAcceptingOrders);
                if (result.Succeeded)
                {
                    TempData["RestaurantSuccess"] = "Changes saved.";
                    return RedirectToAction(nameof(Acceptance));
                }

                ModelState.AddModelError("", result.Error!);
            }

            var current = await restaurants.GetOwnedRestaurantAsync(ownerId);
            if (current == null)
            {
                return Forbid();
            }

            var model = CreateManagementViewModel(current);
            model.Acceptance = form;
            return View("Index", model);
        }

        private static RestaurantManagementViewModel CreateManagementViewModel(RestaurantManagementDetailsDto details)
        {
            var schedule = new RestaurantScheduleFormModel
            {
                RestaurantId = details.Id
            };

            foreach (var day in details.Week.OrderBy(day => day.Day == 0 ? 7 : day.Day))
            {
                schedule.Days.Add(new WorkingDayFormModel
                {
                    Day = day.Day,
                    DayOff = day.DayOff,
                    OpensAt = day.OpensAt,
                    ClosesAt = day.ClosesAt
                });
            }

            var coverage = new RestaurantCoverageFormModel
            {
                RestaurantId = details.Id
            };

            foreach (var district in details.Districts)
            {
                if (district.IsActive && district.IsSelected)
                {
                    coverage.DistrictIds.Add(district.Id);
                }
            }

            return new RestaurantManagementViewModel
            {
                Details = details,
                Information = new RestaurantInformationFormModel
                {
                    RestaurantId = details.Id,
                    RowVersion = details.RowVersion,
                    Name = details.Name,
                    Description = details.Description,
                    Address = details.Address,
                    PhoneNumber = details.PhoneNumber,
                    DeliveryAreaId = details.DeliveryAreaId,
                    ImageUrl = details.ImageUrl,
                    DeliveryFee = details.DeliveryFee
                },
                Schedule = schedule,
                Coverage = coverage,
                Acceptance = new RestaurantAcceptanceFormModel
                {
                    RestaurantId = details.Id,
                    RowVersion = details.RowVersion,
                    IsAcceptingOrders = details.IsAcceptingOrders
                }
            };
        }
    }
}
