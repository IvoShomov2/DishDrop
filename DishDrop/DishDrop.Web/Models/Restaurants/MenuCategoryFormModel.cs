using System.ComponentModel.DataAnnotations;
using DishDrop.Data;

namespace DishDrop.Web.Models.Restaurants
{
    public class MenuCategoryFormModel
    {
        [Required(ErrorMessage = "Презаредете страницата и опитайте отново.")]
        public string RestaurantVersion { get; set; } = "";

        [Required(ErrorMessage = "Въведете име на категорията.")]
        [StringLength(DataConstants.MenuCategory.NameMaxLength, MinimumLength = 2, ErrorMessage = "Името трябва да е от 2 до 50 знака.")]
        [Display(Name = "Име на категорията")]
        public string Name { get; set; } = "";

        [Display(Name = "Ред на показване")]
        public int DisplayOrder { get; set; }

        [Display(Name = "Активна категория")]
        public bool IsActive { get; set; } = true;
    }
}
