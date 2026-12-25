using System.Security.Claims;
using DishDrop.Core.Services.Accounts;
using DishDrop.Data.Entities;
using DishDrop.Web.Models.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DishDrop.Web.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public class ChangePasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> users;
        private readonly SignInManager<ApplicationUser> signIn;
        private readonly IAccountService accounts;

        public ChangePasswordModel(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, IAccountService accounts)
        {
            this.users = users;
            this.signIn = signIn;
            this.accounts = accounts;
        }

        [BindProperty]
        public ChangePasswordFormModel Input { get; set; } = new ChangePasswordFormModel();

        public bool CanManageAddresses { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            if (await accounts.GetProfileAsync(userId) == null)
            {
                return Forbid();
            }
            CanManageAddresses = await accounts.IsEligibleCustomerAsync(userId);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Challenge();
            }
            if (await accounts.GetProfileAsync(userId) == null)
            {
                return Forbid();
            }
            CanManageAddresses = await accounts.IsEligibleCustomerAsync(userId);
            if (!ModelState.IsValid)
            {
                return Page();
            }
            var user = await users.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }
            var result = await users.ChangePasswordAsync(user, Input.OldPassword, Input.NewPassword);
            if (!result.Succeeded)
            {
                ModelState.AddModelError("", "Password was not changed. Check your current password and the new password requirements.");
                return Page();
            }
            await signIn.RefreshSignInAsync(user);
            TempData["StatusMessage"] = "Password changed successfully.";
            return RedirectToPage("./Index");
        }
    }
}
