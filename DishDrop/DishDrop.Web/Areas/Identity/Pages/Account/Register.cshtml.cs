using System.ComponentModel.DataAnnotations;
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
        public InputModel Input { get; set; } = new InputModel();

        public string ReturnUrl { get; set; } = "/";

        public class InputModel
        {
            [Required(ErrorMessage = "Въведете име.")]
            [StringLength(50, MinimumLength = 2, ErrorMessage = "Името трябва да е между 2 и 50 знака.")]
            [Display(Name = "Име")]
            public string FirstName { get; set; } = "";

            [Required(ErrorMessage = "Въведете фамилия.")]
            [StringLength(50, MinimumLength = 2, ErrorMessage = "Фамилията трябва да е между 2 и 50 знака.")]
            [Display(Name = "Фамилия")]
            public string LastName { get; set; } = "";

            [Required(ErrorMessage = "Въведете имейл.")]
            [EmailAddress(ErrorMessage = "Въведете валиден имейл адрес.")]
            [StringLength(254, ErrorMessage = "Имейлът може да е до 254 знака.")]
            [Display(Name = "Имейл")]
            public string Email { get; set; } = "";

            [Required(ErrorMessage = "Въведете парола.")]
            [StringLength(100, MinimumLength = 8, ErrorMessage = "Паролата трябва да е между 8 и 100 знака.")]
            [RegularExpression(@"^(?=[\s\S]*[A-Z])(?=[\s\S]*[a-z])(?=[\s\S]*[0-9])[\s\S]+$", ErrorMessage = "Паролата трябва да съдържа главна буква, малка буква и цифра.")]
            [DataType(DataType.Password)]
            [Display(Name = "Парола")]
            public string Password { get; set; } = "";

            [Required(ErrorMessage = "Потвърдете паролата.")]
            [DataType(DataType.Password)]
            [Compare(nameof(Password), ErrorMessage = "Паролите не съвпадат.")]
            [Display(Name = "Повторете паролата")]
            public string ConfirmPassword { get; set; } = "";
        }

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl != null && Url.IsLocalUrl(returnUrl) ? returnUrl : "/";
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            OnGet(returnUrl);
            Input.FirstName = Input.FirstName?.Trim() ?? "";
            Input.LastName = Input.LastName?.Trim() ?? "";
            Input.Email = Input.Email?.Trim() ?? "";
            ModelState.Clear();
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
            await signIn.SignInAsync(user!, false);
            return LocalRedirect(ReturnUrl);
        }
    }
}
