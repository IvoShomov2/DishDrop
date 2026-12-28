namespace DishDrop.Core.DTOs.Cart
{
    public class CartChangeResultDto
    {
        public string? Error { get; set; }
        public bool RequiresReplacement { get; set; }
        public string? CurrentRestaurantName { get; set; }
        public string? NewRestaurantName { get; set; }
        public string? RowVersion { get; set; }
    }
}
