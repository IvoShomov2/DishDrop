using DishDrop.Web.Models.Accounts;
using DishDrop.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DishDrop.Web.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class LoginModel : PageModel
    {
        private readonly UserManager<ApplicationUser> users;
        private readonly SignInManager<ApplicationUser> signIn;

        public LoginModel(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn)
        {
            this.users = users;
            this.signIn = signIn;
        }

        [BindProperty]
        public LoginFormModel Input { get; set; } = new LoginFormModel();

        public string ReturnUrl { get; set; } = "/";

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = "/";
            if (returnUrl != null && Url.IsLocalUrl(returnUrl))
            {
                ReturnUrl = returnUrl;
            }
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            OnGet(returnUrl);
            Input.Email = Input.Email?.Trim() ?? "";
            ModelState.Remove("Input.Email");
            if (!TryValidateModel(Input, nameof(Input)))
            {
                if (ModelState.TryGetValue("Input.RememberMe", out var rememberMeState)
                    && rememberMeState.Errors.Count > 0)
                {
                    // Keep the binding error, but give the checkbox a renderable boolean value.
                    ModelState.SetModelValue("Input.RememberMe", Input.RememberMe, Input.RememberMe.ToString());
                }
                return Page();
            }
            var user = await users.FindByEmailAsync(Input.Email);
            if (user != null)
            {
                var result = await signIn.PasswordSignInAsync(user, Input.Password, Input.RememberMe, lockoutOnFailure: true);
                if (result.Succeeded)
                {
                    await HttpContext.Session.LoadAsync();
                    HttpContext.Session.Remove("Browsing.Street");
                    HttpContext.Session.Remove("Browsing.District");
                    HttpContext.Session.Remove("Browsing.SavedAddressId");
                    HttpContext.Session.Remove("Browsing.User");
                    await HttpContext.Session.CommitAsync();
                    return LocalRedirect(ReturnUrl);
                }
                if (result.RequiresTwoFactor)
                {
                    return RedirectToPage("./LoginWith2fa", new { ReturnUrl, RememberMe = Input.RememberMe });
                }
            }
            ModelState.AddModelError("", "Неуспешен вход. Проверете данните си или опитайте по-късно.");
            return Page();
        }
    }
}
