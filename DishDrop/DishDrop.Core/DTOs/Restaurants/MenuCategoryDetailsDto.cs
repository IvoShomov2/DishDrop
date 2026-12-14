namespace DishDrop.Core.DTOs.Restaurants
{
    public class MenuCategoryDetailsDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public int DisplayOrder { get; set; }

        public bool IsActive { get; set; }

        public List<DishDetailsDto> Dishes { get; set; } = new List<DishDetailsDto>();
    }
}
