using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantAcceptanceFormModel
    {
        public int RestaurantId { get; set; }

        [Required]
        public string RowVersion { get; set; } = "";

        public bool IsAcceptingOrders { get; set; }
    }
}
