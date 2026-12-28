using System.Security.Claims;
using DishDrop.Core.DTOs.Accounts;
using DishDrop.Core.Services.Accounts;
using DishDrop.Core.Services.Catalog;
using DishDrop.Data;
using DishDrop.Web.Models.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DishDrop.Web.Controllers
{
    [Authorize(Roles = RoleNames.Customer)]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public class CustomerAddressesController : Controller
    {
        private readonly ICustomerAddressService addresses;
        private readonly IAccountService accounts;
        private readonly IPublicCatalogService catalog;

        public CustomerAddressesController(ICustomerAddressService addresses, IAccountService accounts, IPublicCatalogService catalog)
        {
            this.addresses = addresses;
            this.accounts = accounts;
            this.catalog = catalog;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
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
            return View(await addresses.GetAddressesAsync(userId));
        }

        [HttpGet]
        public async Task<IActionResult> Add(bool checkout = false)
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
            ViewData["Checkout"] = checkout;
            var form = new CustomerAddressFormModel();
            await PopulateDistrictsAsync(form);
            return View("Form", form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(CustomerAddressFormModel form, bool checkout = false)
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
            ViewData["Checkout"] = checkout;
            ValidateForm(form);
            if (ModelState.IsValid)
            {
                var input = new CustomerAddressInputDto
                {
                    DeliveryAreaId = form.DeliveryAreaId,
                    StreetAddress = form.StreetAddress,
                    Entrance = form.Entrance,
                    Floor = form.Floor,
                    Apartment = form.Apartment,
                    DeliveryInstructions = form.DeliveryInstructions
                };
                var error = await addresses.AddAddressAsync(userId, input);
                if (error == null)
                {
                    TempData["AddressSuccess"] = "Address added.";
                    return checkout ? RedirectToAction("Index", "Checkout") : RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", error);
            }
            await PopulateDistrictsAsync(form);
            return View("Form", form);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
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
            var address = await addresses.GetAddressAsync(userId, id);
            if (address == null)
            {
                return NotFound();
            }
            var form = new CustomerAddressFormModel
            {
                DeliveryAreaId = address.DeliveryAreaId,
                StreetAddress = address.StreetAddress,
                Entrance = address.Entrance,
                Floor = address.Floor,
                Apartment = address.Apartment,
                DeliveryInstructions = address.DeliveryInstructions
            };
            ViewData["AddressId"] = id;
            await PopulateDistrictsAsync(form);
            return View("Form", form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CustomerAddressFormModel form)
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
            if (await addresses.GetAddressAsync(userId, id) == null)
            {
                return NotFound();
            }
            ViewData["AddressId"] = id;
            ValidateForm(form);
            if (ModelState.IsValid)
            {
                var input = new CustomerAddressInputDto
                {
                    DeliveryAreaId = form.DeliveryAreaId,
                    StreetAddress = form.StreetAddress,
                    Entrance = form.Entrance,
                    Floor = form.Floor,
                    Apartment = form.Apartment,
                    DeliveryInstructions = form.DeliveryInstructions
                };
                var error = await addresses.EditAddressAsync(userId, id, input);
                if (error == null)
                {
                    TempData["AddressSuccess"] = "Address changes saved.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", error);
            }
            await PopulateDistrictsAsync(form);
            return View("Form", form);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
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
            var address = await addresses.GetAddressAsync(userId, id);
            if (address == null)
            {
                return NotFound();
            }
            return View(address);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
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
            var address = await addresses.GetAddressAsync(userId, id);
            if (address == null)
            {
                return NotFound();
            }
            var error = await addresses.DeleteAddressAsync(userId, id);
            if (error != null)
            {
                ModelState.AddModelError("", error);
                return View("Delete", address);
            }
            TempData["AddressSuccess"] = "Address deleted.";
            return RedirectToAction(nameof(Index));
        }

        private void ValidateForm(CustomerAddressFormModel form)
        {
            form.StreetAddress = form.StreetAddress?.Trim() ?? "";
            form.Entrance = string.IsNullOrWhiteSpace(form.Entrance) ? null : form.Entrance.Trim();
            form.Floor = string.IsNullOrWhiteSpace(form.Floor) ? null : form.Floor.Trim();
            form.Apartment = string.IsNullOrWhiteSpace(form.Apartment) ? null : form.Apartment.Trim();
            form.DeliveryInstructions = string.IsNullOrWhiteSpace(form.DeliveryInstructions) ? null : form.DeliveryInstructions.Trim();
            ModelState.Remove(nameof(form.StreetAddress));
            ModelState.Remove(nameof(form.Entrance));
            ModelState.Remove(nameof(form.Floor));
            ModelState.Remove(nameof(form.Apartment));
            ModelState.Remove(nameof(form.DeliveryInstructions));
            TryValidateModel(form);
        }

        private async Task PopulateDistrictsAsync(CustomerAddressFormModel form)
        {
            var districts = await catalog.GetDistrictsAsync();
            form.Districts.Clear();
            foreach (var district in districts)
            {
                form.Districts.Add(new SelectListItem(district.Name, district.Id.ToString()));
            }
        }
    }
}
