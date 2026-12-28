using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Cart
{
    public class CartQuantityFormModel
    {
        [Range(1, int.MaxValue)]
        public int ItemId { get; set; }

        [Range(1, 99, ErrorMessage = "Quantity must be between 1 and 99.")]
        public int Quantity { get; set; }

        [Required]
        public string RowVersion { get; set; } = null!;
    }
}
