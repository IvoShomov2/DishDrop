namespace DishDrop.Core.DTOs.Restaurants
{
    public class RestaurantOperationResultDto
    {
        public RestaurantOperationResultDto(bool succeeded, string? error = null)
        {
            Succeeded = succeeded;
            Error = error;
        }

        public bool Succeeded { get; }

        public string? Error { get; }
    }
}
