using System.Security.Claims;
using DishDrop.Core.Services.Accounts;
using DishDrop.Core.Services.Orders;
using DishDrop.Data;
using DishDrop.Web.Models.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DishDrop.Web.Controllers
{
    [Authorize(Roles = RoleNames.Customer)]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public class CustomerOrdersController : Controller
    {
        private readonly ICustomerOrderService orders;
        private readonly IAccountService accounts;

        public CustomerOrdersController(ICustomerOrderService orders, IAccountService accounts)
        {
            this.orders = orders;
            this.accounts = accounts;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            var result = await orders.GetOrdersAsync(userId);
            if (result == null)
            {
                return Forbid();
            }
            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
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
            var details = await orders.GetDetailsAsync(userId, id);
            if (details == null)
            {
                return NotFound();
            }
            return View(details);
        }

        [HttpGet]
        public async Task<IActionResult> Cancel(int id)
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
            var details = await orders.GetDetailsAsync(userId, id);
            if (details == null)
            {
                return NotFound();
            }
            if (!details.CanCancel)
            {
                TempData["OrderError"] = "This order cannot be cancelled.";
                return RedirectToAction(nameof(Details), new { id });
            }
            return View(new OrderCancellationViewModel
            {
                Details = details,
                Form = new CancelOrderFormModel { Id = id, RowVersion = details.RowVersion }
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel([Bind(Prefix = "Form")] CancelOrderFormModel form)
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
            var details = await orders.GetDetailsAsync(userId, form.Id);
            if (details == null)
            {
                return NotFound();
            }
            if (!details.CanCancel)
            {
                TempData["OrderError"] = "This order cannot be cancelled.";
                return RedirectToAction(nameof(Details), new { id = form.Id });
            }
            if (!ModelState.IsValid)
            {
                return View(new OrderCancellationViewModel { Details = details, Form = form });
            }

            var error = await orders.CancelAsync(userId, form.Id, form.Reason, form.RowVersion);
            if (error != null)
            {
                TempData["OrderError"] = error;
            }
            else
            {
                TempData["OrderSuccess"] = "Your order was cancelled.";
            }
            return RedirectToAction(nameof(Details), new { id = form.Id });
        }
    }
}
