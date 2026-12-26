using System.ComponentModel.DataAnnotations;
using DishDrop.Core.DTOs.Accounts;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DishDrop.Web.Models.Catalog
{
    public class DeliveryLocationFormModel
    {
        [Required(ErrorMessage = "Enter a street and number.")]
        [StringLength(200, MinimumLength = 5, ErrorMessage = "Street and number must be 5 to 200 characters.")]
        [Display(Name = "Street and number")]

        public string StreetAddress { get; set; } = "";

        [Range(1, int.MaxValue, ErrorMessage = "Choose a Sofia district.")]
        [Display(Name = "Sofia district")]

        public int DistrictId { get; set; }


        [BindNever]
        public int? SelectedSavedAddressId { get; set; }

        public bool CanUseSavedAddresses { get; set; }

        public List<CustomerAddressDto> SavedAddresses { get; set; } = new List<CustomerAddressDto>();

        public List<SelectListItem> Districts { get; set; } = new List<SelectListItem>();
    }
}
