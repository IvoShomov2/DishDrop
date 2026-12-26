using System.ComponentModel.DataAnnotations;
using DishDrop.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DishDrop.Web.Models.Restaurants
{
    public class DishFormModel
    {
        public string? RowVersion { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Choose a category from your restaurant.")]
        [Display(Name = "Category")]
        public int MenuCategoryId { get; set; }

        [Required(ErrorMessage = "Enter a dish name.")]
        [StringLength(DataConstants.Dish.NameMaxLength, MinimumLength = 2, ErrorMessage = "Name must be 2 to 100 characters.")]
        [Display(Name = "Dish name")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Enter a description.")]
        [StringLength(DataConstants.Dish.DescriptionMaxLength, MinimumLength = 5, ErrorMessage = "Description must be 5 to 1000 characters.")]
        [Display(Name = "Description and allergens")]
        public string Description { get; set; } = "";

        [Required(ErrorMessage = "Enter the portion.")]
        [StringLength(DataConstants.Dish.PortionTextMaxLength, MinimumLength = 1, ErrorMessage = "Portion must be 1 to 50 characters.")]
        [Display(Name = "Portion (e.g. 350 g)")]
        public string PortionText { get; set; } = "";

        [Required(ErrorMessage = "Enter a price.")]
        [Range(typeof(decimal), "0.01", "999.99", ErrorMessage = "Price must be 0.01 to 999.99 EUR.")]
        [Display(Name = "Price (EUR)")]
        public decimal? Price { get; set; }

        [StringLength(DataConstants.Dish.ImagePathMaxLength, ErrorMessage = "Image URL must be at most 2048 characters.")]
        [Display(Name = "Image (HTTP/HTTPS URL, optional)")]
        public string? ImageUrl { get; set; }

        [Display(Name = "Display order")]
        public int DisplayOrder { get; set; }

        [Display(Name = "Active dish")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Available now")]
        public bool IsAvailable { get; set; } = true;

        public List<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
    }
}
