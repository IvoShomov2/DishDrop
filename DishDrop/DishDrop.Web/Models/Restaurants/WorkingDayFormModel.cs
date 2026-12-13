using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Restaurants
{
    public class WorkingDayFormModel
    {
        [Range(0, 6)]
        public int Day { get; set; }

        public bool DayOff { get; set; }

        public TimeOnly? OpensAt { get; set; }

        public TimeOnly? ClosesAt { get; set; }
    }
}
