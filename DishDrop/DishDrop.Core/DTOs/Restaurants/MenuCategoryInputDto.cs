namespace DishDrop.Core.DTOs.Restaurants
{
    public class MenuCategoryInputDto
    {
        public string Name { get; set; } = "";

        public int DisplayOrder { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
