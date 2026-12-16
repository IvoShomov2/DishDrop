using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Accounts
{
    public class ChangePasswordFormModel
    {
        [Required(ErrorMessage = "Въведете текущата парола.")]
        [DataType(DataType.Password)]
        [Display(Name = "Текуща парола")]
        public string OldPassword { get; set; } = "";

        [Required(ErrorMessage = "Въведете нова парола.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Паролата трябва да е между 8 и 100 знака.")]
        [RegularExpression(@"^(?=[\s\S]*[A-Z])(?=[\s\S]*[a-z])(?=[\s\S]*[0-9])[\s\S]+$", ErrorMessage = "Паролата трябва да съдържа главна буква, малка буква и цифра.")]
        [DataType(DataType.Password)]
        [Display(Name = "Нова парола")]
        public string NewPassword { get; set; } = "";

        [Required(ErrorMessage = "Потвърдете новата парола.")]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "Паролите не съвпадат.")]
        [Display(Name = "Повторете новата парола")]
        public string ConfirmPassword { get; set; } = "";
    }
}
