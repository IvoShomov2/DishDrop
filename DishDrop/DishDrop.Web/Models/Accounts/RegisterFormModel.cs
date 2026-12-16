using DishDrop.Data;
using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Accounts
{
    public class RegisterFormModel
    {
        [Required(ErrorMessage = "Въведете име.")]
        [StringLength(DataConstants.ApplicationUser.FirstNameMaxLength, MinimumLength = 2, ErrorMessage = "Името трябва да е между 2 и 50 знака.")]
        [Display(Name = "Име")]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "Въведете фамилия.")]
        [StringLength(DataConstants.ApplicationUser.LastNameMaxLength, MinimumLength = 2, ErrorMessage = "Фамилията трябва да е между 2 и 50 знака.")]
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
}
