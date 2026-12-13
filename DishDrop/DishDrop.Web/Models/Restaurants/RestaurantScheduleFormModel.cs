using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantScheduleFormModel
    {
        public int RestaurantId { get; set; }

        [Required]
        public string RowVersion { get; set; } = "";

        public List<WorkingDayFormModel> Days { get; set; } = new List<WorkingDayFormModel>();
    }
}
