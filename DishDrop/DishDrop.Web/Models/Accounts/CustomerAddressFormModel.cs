using System.ComponentModel.DataAnnotations;
using DishDrop.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DishDrop.Web.Models.Accounts
{
    public class CustomerAddressFormModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Изберете район на София.")]
        [Display(Name = "Район на София")]
        public int DeliveryAreaId { get; set; }

        [Required(ErrorMessage = "Въведете улица и номер.")]
        [StringLength(DataConstants.CustomerAddress.StreetAddressMaxLength, MinimumLength = 5, ErrorMessage = "Улицата и номерът трябва да са от 5 до 200 знака.")]
        [Display(Name = "Улица и номер")]
        public string StreetAddress { get; set; } = "";

        [StringLength(DataConstants.CustomerAddress.EntranceMaxLength, ErrorMessage = "Входът може да е до 20 знака.")]
        [Display(Name = "Вход")]
        public string? Entrance { get; set; }

        [StringLength(DataConstants.CustomerAddress.FloorMaxLength, ErrorMessage = "Етажът може да е до 20 знака.")]
        [Display(Name = "Етаж")]
        public string? Floor { get; set; }

        [StringLength(DataConstants.CustomerAddress.ApartmentMaxLength, ErrorMessage = "Апартаментът може да е до 20 знака.")]
        [Display(Name = "Апартамент")]
        public string? Apartment { get; set; }

        [StringLength(DataConstants.CustomerAddress.DeliveryInstructionsMaxLength, ErrorMessage = "Указанията могат да са до 500 знака.")]
        [Display(Name = "Указания за доставка")]
        public string? DeliveryInstructions { get; set; }

        public List<SelectListItem> Districts { get; set; } = new List<SelectListItem>();
    }
}
