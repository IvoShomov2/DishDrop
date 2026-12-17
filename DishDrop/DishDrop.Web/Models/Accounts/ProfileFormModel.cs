using System.ComponentModel.DataAnnotations;
using DishDrop.Data;

namespace DishDrop.Web.Models.Accounts
{
    public class ProfileFormModel
    {
        [Required(ErrorMessage = "Въведете име.")]
        [StringLength(DataConstants.ApplicationUser.FirstNameMaxLength, MinimumLength = 2, ErrorMessage = "Името трябва да е между 2 и 50 знака.")]
        [Display(Name = "Име")]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "Въведете фамилия.")]
        [StringLength(DataConstants.ApplicationUser.LastNameMaxLength, MinimumLength = 2, ErrorMessage = "Фамилията трябва да е между 2 и 50 знака.")]
        [Display(Name = "Фамилия")]
        public string LastName { get; set; } = "";

        [StringLength(30, ErrorMessage = "Телефонът може да е до 30 знака.")]
        [RegularExpression(@"^\+?(?:[ -]*[0-9]){7,15}[ -]*$", ErrorMessage = "Въведете 7–15 цифри с незадължителен плюс, интервали и тирета.")]
        [Display(Name = "Телефон (незадължително)")]
        public string? PhoneNumber { get; set; }
    }
}
