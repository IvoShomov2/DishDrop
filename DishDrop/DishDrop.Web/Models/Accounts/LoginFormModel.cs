using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Accounts
{
    public class LoginFormModel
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
}
