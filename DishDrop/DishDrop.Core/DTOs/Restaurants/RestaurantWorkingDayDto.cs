namespace DishDrop.Core.DTOs.Restaurants
{
    public class RestaurantWorkingDayDto
    {
        public int Day { get; set; }

        public bool DayOff { get; set; } = true;

        public TimeOnly? OpensAt { get; set; }

        public TimeOnly? ClosesAt { get; set; }
    }
}
