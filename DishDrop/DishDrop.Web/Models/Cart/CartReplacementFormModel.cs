using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Cart
{
    public class CartReplacementFormModel
    {
        [Range(1, int.MaxValue)]
        public int DishId { get; set; }

        [Range(1, int.MaxValue)]
        public int RestaurantId { get; set; }

        [Required]
        public string RowVersion { get; set; } = null!;
    }
}
