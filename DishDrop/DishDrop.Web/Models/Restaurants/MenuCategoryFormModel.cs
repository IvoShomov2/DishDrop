using System.ComponentModel.DataAnnotations;
using DishDrop.Data;

namespace DishDrop.Web.Models.Restaurants
{
    public class MenuCategoryFormModel
    {
        [Required(ErrorMessage = "Enter a category name.")]
        [StringLength(DataConstants.MenuCategory.NameMaxLength, MinimumLength = 2, ErrorMessage = "Name must be 2 to 50 characters.")]
        [Display(Name = "Category name")]
        public string Name { get; set; } = "";

        [Display(Name = "Display order")]
        public int DisplayOrder { get; set; }

        [Display(Name = "Active category")]
        public bool IsActive { get; set; } = true;
    }
}
