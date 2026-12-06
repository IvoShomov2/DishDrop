using System.ComponentModel.DataAnnotations;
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
        public InputModel Input { get; set; } = new InputModel();

        public string ReturnUrl { get; set; } = "/";

        public class InputModel
        {
            [Required(ErrorMessage = "Въведете имейл.")]
            [EmailAddress(ErrorMessage = "Въведете валиден имейл адрес.")]
            [StringLength(254, ErrorMessage = "Имейлът може да е до 254 знака.")]
            [Display(Name = "Имейл")]
            public string Email { get; set; } = "";

            [Required(ErrorMessage = "Въведете парола.")]
            [DataType(DataType.Password)]
            [Display(Name = "Парола")]
            public string Password { get; set; } = "";

            [Display(Name = "Запомни ме")]
            public bool RememberMe { get; set; }
        }

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl != null && Url.IsLocalUrl(returnUrl) ? returnUrl : "/";
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            OnGet(returnUrl);
            Input.Email = Input.Email?.Trim() ?? "";
            ModelState.Clear();
            if (!TryValidateModel(Input, nameof(Input)))
            {
                return Page();
            }
            var user = await users.FindByEmailAsync(Input.Email);
            if (user != null)
            {
                var result = await signIn.PasswordSignInAsync(user, Input.Password, Input.RememberMe, lockoutOnFailure: true);
                if (result.Succeeded)
                {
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
