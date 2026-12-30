using System.Security.Claims;
using DishDrop.Core.Services.Orders;
using DishDrop.Data;
using DishDrop.Web.Models.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DishDrop.Web.Controllers
{
    [Authorize(Roles = RoleNames.Restaurant)]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    [Route("MyRestaurant/Orders")]
    public class RestaurantOrdersController : Controller
    {
        private readonly IRestaurantOrderService orders;

        public RestaurantOrdersController(IRestaurantOrderService orders)
        {
            this.orders = orders;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var result = await orders.GetOrdersAsync(ownerId);
            if (result == null)
            {
                return Forbid();
            }

            return View(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var details = await orders.GetDetailsAsync(ownerId, id);
            if (details == null)
            {
                return NotFound();
            }

            return View(details);
        }

        [HttpPost("{id:int}/Accept")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept([FromRoute] int id, string rowVersion)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }

            var error = await orders.AcceptAsync(ownerId, id, rowVersion);
            if (error != null)
            {
                TempData["RestaurantOrderError"] = error;
            }
            else
            {
                TempData["RestaurantOrderSuccess"] = "Order accepted.";
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet("{id:int}/Reject")]
        public async Task<IActionResult> Reject(int id)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }

            var details = await orders.GetDetailsAsync(ownerId, id);
            if (details == null)
            {
                return NotFound();
            }
            if (!details.CanReview)
            {
                TempData["RestaurantOrderError"] = "This order cannot be rejected.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return View(new RejectOrderViewModel
            {
                Details = details,
                Form = new RejectOrderFormModel { RowVersion = details.RowVersion }
            });
        }

        [HttpPost("{id:int}/Reject")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject([FromRoute] int id, [Bind(Prefix = "Form")] RejectOrderFormModel form)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                var details = await orders.GetDetailsAsync(ownerId, id);
                if (details == null)
                {
                    return NotFound();
                }
                if (!details.CanReview)
                {
                    TempData["RestaurantOrderError"] = "This order cannot be rejected.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                return View(new RejectOrderViewModel { Details = details, Form = form });
            }

            var error = await orders.RejectAsync(ownerId, id, form.Reason, form.RowVersion);
            if (error != null)
            {
                TempData["RestaurantOrderError"] = error;
            }
            else
            {
                TempData["RestaurantOrderSuccess"] = "Order rejected.";
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost("{id:int}/Prepare")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Prepare([FromRoute] int id, string rowVersion)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }

            var error = await orders.StartPreparingAsync(ownerId, id, rowVersion);
            if (error != null)
            {
                TempData["RestaurantOrderError"] = error;
            }
            else
            {
                TempData["RestaurantOrderSuccess"] = "Preparation started.";
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost("{id:int}/Ready")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ready([FromRoute] int id, string rowVersion)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }

            var error = await orders.MarkReadyAsync(ownerId, id, rowVersion);
            if (error != null)
            {
                TempData["RestaurantOrderError"] = error;
                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["RestaurantOrderSuccess"] = "Order ready for pickup.";
            return RedirectToAction(nameof(Index));
        }
    }
}
