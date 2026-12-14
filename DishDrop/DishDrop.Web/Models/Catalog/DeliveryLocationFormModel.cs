using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DishDrop.Web.Models.Catalog
{
    public class DeliveryLocationFormModel
    {
        [Required(ErrorMessage = "Въведете улица и номер.")]
        [StringLength(200, MinimumLength = 5, ErrorMessage = "Улицата и номерът трябва да са от 5 до 200 знака.")]
        [Display(Name = "Улица и номер")]

        public string StreetAddress { get; set; } = "";

        [Range(1, int.MaxValue, ErrorMessage = "Изберете район на София.")]
        [Display(Name = "Район на София")]

        public int DistrictId { get; set; }


        public List<SelectListItem> Districts { get; set; } = new List<SelectListItem>();
    }
}
