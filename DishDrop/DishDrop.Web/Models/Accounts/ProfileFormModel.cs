using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Accounts
{
    public class ProfileFormModel
    {
        [Required]
        [StringLength(100)]
        public string FirstName { get; set; } = "";

        [Required]
        [StringLength(100)]
        public string LastName { get; set; } = "";

        [Phone]
        [StringLength(30)]
        public string? PhoneNumber { get; set; }
    }
}
