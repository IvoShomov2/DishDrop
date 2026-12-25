using DishDrop.Data;
using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Accounts
{
    public class RegisterFormModel
    {
        [Required(ErrorMessage = "Enter your first name.")]
        [StringLength(DataConstants.ApplicationUser.FirstNameMaxLength, MinimumLength = 2, ErrorMessage = "First name must be between 2 and 50 characters.")]
        [Display(Name = "First name")]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "Enter your last name.")]
        [StringLength(DataConstants.ApplicationUser.LastNameMaxLength, MinimumLength = 2, ErrorMessage = "Last name must be between 2 and 50 characters.")]
        [Display(Name = "Last name")]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(254, ErrorMessage = "Email must be at most 254 characters.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Enter your password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be 8–100 characters.")]
        [RegularExpression(@"^(?=[\s\S]*[A-Z])(?=[\s\S]*[a-z])(?=[\s\S]*[0-9])[\s\S]+$", ErrorMessage = "Password must contain an uppercase letter, a lowercase letter and a digit.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Confirm your password.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        [Display(Name = "Repeat password")]
        public string ConfirmPassword { get; set; } = "";
    }
}
