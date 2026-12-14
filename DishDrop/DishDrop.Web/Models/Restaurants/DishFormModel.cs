using System.ComponentModel.DataAnnotations;
using DishDrop.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DishDrop.Web.Models.Restaurants
{
    public class DishFormModel
    {
        public string? RowVersion { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Изберете категория от своя ресторант.")]
        [Display(Name = "Категория")]
        public int MenuCategoryId { get; set; }

        [Required(ErrorMessage = "Въведете име на ястието.")]
        [StringLength(DataConstants.Dish.NameMaxLength, MinimumLength = 2, ErrorMessage = "Името трябва да е от 2 до 100 знака.")]
        [Display(Name = "Име на ястието")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Въведете описание.")]
        [StringLength(DataConstants.Dish.DescriptionMaxLength, MinimumLength = 5, ErrorMessage = "Описанието трябва да е от 5 до 1000 знака.")]
        [Display(Name = "Описание и алергени")]
        public string Description { get; set; } = "";

        [Required(ErrorMessage = "Въведете порция.")]
        [StringLength(DataConstants.Dish.PortionTextMaxLength, MinimumLength = 1, ErrorMessage = "Порцията трябва да е от 1 до 50 знака.")]
        [Display(Name = "Порция (напр. 350 г)")]
        public string PortionText { get; set; } = "";

        [Required(ErrorMessage = "Въведете цена.")]
        [Range(typeof(decimal), "0.01", "999.99", ErrorMessage = "Цената трябва да е от 0.01 до 999.99 EUR.")]
        [Display(Name = "Цена (EUR)")]
        public decimal? Price { get; set; }

        [StringLength(DataConstants.Dish.ImagePathMaxLength, ErrorMessage = "Адресът на снимката може да е до 2048 знака.")]
        [Display(Name = "Снимка (HTTP/HTTPS URL, незадължително)")]
        public string? ImageUrl { get; set; }

        [Display(Name = "Ред на показване")]
        public int DisplayOrder { get; set; }

        [Display(Name = "Активно ястие")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Налично в момента")]
        public bool IsAvailable { get; set; } = true;

        public List<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
    }
}
