using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantCoverageFormModel
    {
        public int RestaurantId { get; set; }

        [Required]
        public string RowVersion { get; set; } = "";

        public List<int> DistrictIds { get; set; } = new List<int>();
    }
}
