namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantCoverageFormModel
    {
        public int RestaurantId { get; set; }

        public List<int> DistrictIds { get; set; } = new List<int>();
    }
}
