using System.Security.Claims;
using System.Security.Cryptography;
using DishDrop.Core.Services.Accounts;
using DishDrop.Core.DTOs.Accounts;
using DishDrop.Core.Services.Checkout;
using DishDrop.Data;
using DishDrop.Web.Models.Checkout;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;

namespace DishDrop.Web.Controllers
{
    [Authorize(Roles = RoleNames.Customer)]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public class CheckoutController : Controller
    {
        private readonly ICheckoutService checkout;
        private readonly IAccountService accounts;
        private readonly IDataProtectionProvider protection;

        public CheckoutController(ICheckoutService checkout, IAccountService accounts, IDataProtectionProvider protection)
        {
            this.checkout = checkout;
            this.accounts = accounts;
            this.protection = protection;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            var details = await checkout.GetCheckoutAsync(userId);
            if (details == null)
            {
                return Forbid();
            }
            if (details.Cart.Items.Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            return View(new CheckoutViewModel
            {
                Details = details,
                Form = new CheckoutFormModel
                {
                    Phone = details.PhoneNumber ?? "",
                    AddressId = details.Addresses.Any(a => a.IsDistrictActive) ? null : 0,
                    Quote = CreateQuote(userId, details.QuoteHash)
                }
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Place(CheckoutFormModel form)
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

            if (ModelState.IsValid)
            {
                string[]? quote = null;
                try
                {
                    quote = protection.CreateProtector("DishDrop.Checkout", userId).Unprotect(form.Quote).Split('|');
                }
                catch (CryptographicException)
                {
                    ModelState.AddModelError("", "The checkout confirmation is invalid. Review your order again.");
                }
                if (quote != null && quote.Length == 2 && Guid.TryParse(quote[0], out var token))
                {
                    CustomerAddressInputDto? newAddress = null;
                    if (form.AddressId == 0)
                    {
                        newAddress = new CustomerAddressInputDto
                        {
                            DeliveryAreaId = form.DeliveryAreaId,
                            StreetAddress = form.StreetAddress ?? "",
                            Entrance = form.Entrance,
                            Floor = form.Floor,
                            Apartment = form.Apartment
                        };
                    }
                    var result = await checkout.PlaceOrderAsync(userId, form.AddressId!.Value, form.Phone,
                        form.Note, token, quote[1], newAddress, newAddress != null && form.SaveAddress);
                    if (result.OrderNumber != null)
                    {
                        return RedirectToAction(nameof(Confirmation), new { orderNumber = result.OrderNumber });
                    }
                    ModelState.AddModelError("", result.Error ?? "Please review your order.");
                }
                else if (ModelState.IsValid)
                {
                    ModelState.AddModelError("", "The checkout confirmation is invalid. Review your order again.");
                }
            }

            var details = await checkout.GetCheckoutAsync(userId);
            if (details == null)
            {
                return Forbid();
            }
            if (details.Cart.Items.Count == 0)
            {
                TempData["CartError"] = "Your cart is empty or was already submitted.";
                return RedirectToAction("Index", "Cart");
            }
            form.Quote = CreateQuote(userId, details.QuoteHash);
            ModelState.Remove(nameof(form.Quote));
            return View("Index", new CheckoutViewModel { Details = details, Form = form });
        }

        [HttpGet]
        public async Task<IActionResult> Confirmation(string orderNumber)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            var number = await checkout.GetConfirmationAsync(userId, orderNumber);
            if (number == null)
            {
                return NotFound();
            }
            return View(model: number);
        }

        private string CreateQuote(string userId, string hash)
        {
            return protection.CreateProtector("DishDrop.Checkout", userId).Protect(Guid.NewGuid().ToString() + "|" + hash);
        }
    }
}
