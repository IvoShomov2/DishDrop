using DishDrop.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DishDrop.Web.Areas.Identity.Pages.Account
{
    [Authorize]
    [ValidateAntiForgeryToken]
    public class LogoutModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> signIn;

        public LogoutModel(SignInManager<ApplicationUser> signIn)
        {
            this.signIn = signIn;
        }

        public IActionResult OnGet()
        {
            return StatusCode(StatusCodes.Status405MethodNotAllowed);
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            await signIn.SignOutAsync();
            return LocalRedirect(returnUrl != null && Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
        }
    }
}
