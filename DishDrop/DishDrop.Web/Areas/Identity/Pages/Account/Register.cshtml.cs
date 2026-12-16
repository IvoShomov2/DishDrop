using DishDrop.Web.Models.Accounts;
using DishDrop.Core.Services.Accounts;
using DishDrop.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DishDrop.Web.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class RegisterModel : PageModel
    {
        private readonly IAccountService accounts;
        private readonly UserManager<ApplicationUser> users;
        private readonly SignInManager<ApplicationUser> signIn;

        public RegisterModel(IAccountService accounts, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn)
        {
            this.accounts = accounts;
            this.users = users;
            this.signIn = signIn;
        }

        [BindProperty]
        public RegisterFormModel Input { get; set; } = new RegisterFormModel();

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
            Input.FirstName = Input.FirstName?.Trim() ?? "";
            Input.LastName = Input.LastName?.Trim() ?? "";
            Input.Email = Input.Email?.Trim() ?? "";
            ModelState.Remove("Input.FirstName");
            ModelState.Remove("Input.LastName");
            ModelState.Remove("Input.Email");
            if (!TryValidateModel(Input, nameof(Input)))
            {
                return Page();
            }
            var result = await accounts.RegisterCustomerAsync(Input.FirstName, Input.LastName, Input.Email, Input.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error);
                }
                return Page();
            }
            var user = await users.FindByIdAsync(result.UserId!);
            await HttpContext.Session.LoadAsync();
            HttpContext.Session.Remove("Browsing.Street");
            HttpContext.Session.Remove("Browsing.District");
            HttpContext.Session.Remove("Browsing.SavedAddressId");
            HttpContext.Session.Remove("Browsing.User");
            await HttpContext.Session.CommitAsync();
            await signIn.SignInAsync(user!, false);
            return LocalRedirect(ReturnUrl);
        }
    }
}
