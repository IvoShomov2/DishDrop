using System.ComponentModel.DataAnnotations;
using DishDrop.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DishDrop.Web.Models.Accounts
{
    public class CustomerAddressFormModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Choose a Sofia district.")]
        [Display(Name = "Sofia district")]
        public int DeliveryAreaId { get; set; }

        [Required(ErrorMessage = "Enter a street and number.")]
        [StringLength(DataConstants.CustomerAddress.StreetAddressMaxLength, MinimumLength = 5, ErrorMessage = "Street and number must be 5 to 200 characters.")]
        [Display(Name = "Street and number")]
        public string StreetAddress { get; set; } = "";

        [StringLength(DataConstants.CustomerAddress.EntranceMaxLength, ErrorMessage = "Entrance must be at most 20 characters.")]
        [Display(Name = "Entrance")]
        public string? Entrance { get; set; }

        [StringLength(DataConstants.CustomerAddress.FloorMaxLength, ErrorMessage = "Floor must be at most 20 characters.")]
        [Display(Name = "Floor")]
        public string? Floor { get; set; }

        [StringLength(DataConstants.CustomerAddress.ApartmentMaxLength, ErrorMessage = "Apartment must be at most 20 characters.")]
        [Display(Name = "Apartment")]
        public string? Apartment { get; set; }

        [StringLength(DataConstants.CustomerAddress.DeliveryInstructionsMaxLength, ErrorMessage = "Instructions must be at most 500 characters.")]
        [Display(Name = "Delivery instructions")]
        public string? DeliveryInstructions { get; set; }

        public List<SelectListItem> Districts { get; set; } = new List<SelectListItem>();
    }
}
