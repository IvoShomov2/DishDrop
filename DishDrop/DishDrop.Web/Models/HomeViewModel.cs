using DishDrop.Web.Models.Catalog;
namespace DishDrop.Web.Models
{
    public class HomeViewModel
    {
        public bool ShowRestaurantApplication { get; set; }
        public DeliveryLocationFormModel Location { get; set; } = new DeliveryLocationFormModel();
    }
}
