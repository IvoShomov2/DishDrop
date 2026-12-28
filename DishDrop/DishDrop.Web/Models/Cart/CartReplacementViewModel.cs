namespace DishDrop.Web.Models.Cart
{
    public class CartReplacementViewModel
    {
        public CartReplacementFormModel Form { get; set; } = new CartReplacementFormModel();
        public string? CurrentRestaurantName { get; set; }
        public string? NewRestaurantName { get; set; }
    }
}
