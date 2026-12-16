using System.Security.Claims;
using DishDrop.Core.Services.Accounts;
using DishDrop.Web.Models.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DishDrop.Web.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public class IndexModel : PageModel
    {
        private readonly IAccountService accounts;

        public IndexModel(IAccountService accounts)
        {
            this.accounts = accounts;
        }

        [BindProperty]
        public ProfileFormModel Input { get; set; } = new ProfileFormModel();

        public string Email { get; set; } = "";

        public bool CanManageAddresses { get; set; }

        [TempData]
        public string? StatusMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            var profile = await accounts.GetProfileAsync(userId);
            if (profile == null)
            {
                return Forbid();
            }
            Email = profile.Email;
            CanManageAddresses = await accounts.IsEligibleCustomerAsync(userId);
            Input = new ProfileFormModel
            {
                FirstName = profile.FirstName,
                LastName = profile.LastName,
                PhoneNumber = profile.PhoneNumber
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            var profile = await accounts.GetProfileAsync(userId);
            if (profile == null)
            {
                return Forbid();
            }
            Email = profile.Email;
            CanManageAddresses = await accounts.IsEligibleCustomerAsync(userId);
            Input.FirstName = Input.FirstName?.Trim() ?? "";
            Input.LastName = Input.LastName?.Trim() ?? "";
            Input.PhoneNumber = string.IsNullOrWhiteSpace(Input.PhoneNumber) ? null : Input.PhoneNumber.Trim();
            ModelState.Remove("Input.FirstName");
            ModelState.Remove("Input.LastName");
            ModelState.Remove("Input.PhoneNumber");
            TryValidateModel(Input, nameof(Input));
            if (!ModelState.IsValid)
            {
                return Page();
            }
            var errors = await accounts.UpdateProfileAsync(userId, Input.FirstName, Input.LastName, Input.PhoneNumber);
            if (errors.Count > 0)
            {
                foreach (var error in errors)
                {
                    ModelState.AddModelError("", error);
                }
                return Page();
            }
            StatusMessage = "Промените в профила са запазени.";
            return RedirectToPage();
        }
    }
}
