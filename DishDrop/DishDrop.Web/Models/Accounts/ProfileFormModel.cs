using System.ComponentModel.DataAnnotations;
using DishDrop.Data;

namespace DishDrop.Web.Models.Accounts
{
    public class ProfileFormModel
    {
        [Required(ErrorMessage = "Enter your first name.")]
        [StringLength(DataConstants.ApplicationUser.FirstNameMaxLength, MinimumLength = 2, ErrorMessage = "First name must be between 2 and 50 characters.")]
        [Display(Name = "First name")]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "Enter your last name.")]
        [StringLength(DataConstants.ApplicationUser.LastNameMaxLength, MinimumLength = 2, ErrorMessage = "Last name must be between 2 and 50 characters.")]
        [Display(Name = "Last name")]
        public string LastName { get; set; } = "";

        [StringLength(30, ErrorMessage = "Phone must be at most 30 characters.")]
        [RegularExpression(@"^\+?(?:[ -]*[0-9]){7,15}[ -]*$", ErrorMessage = "Enter 7–15 digits with an optional plus, spaces and hyphens.")]
        [Display(Name = "Phone (optional)")]
        public string? PhoneNumber { get; set; }
    }
}
