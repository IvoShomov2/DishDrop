namespace DishDrop.Core.DTOs.Restaurants
{
    public class RestaurantCoverageDistrictDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public bool IsActive { get; set; }

        public bool IsSelected { get; set; }
    }
}
