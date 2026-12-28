using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Cart
{
    public class AddDishFormModel
    {
        [Range(1, int.MaxValue)]
        public int DishId { get; set; }

        [Range(1, int.MaxValue)]
        public int RestaurantId { get; set; }
    }
}
