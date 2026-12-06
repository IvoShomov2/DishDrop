namespace DishDrop.Core.Services.Restaurants
{
    public interface IRestaurantApplicationService
    {
        Task<IReadOnlyList<DistrictChoice>> DistrictsAsync();
        Task<bool> CanApplyAsync(string userId);
        Task<bool> CanReviewAsync(string userId);
        Task<ApplicationDetails?> OwnAsync(string userId);
        Task<ApplicationDetails?> AdminDetailsAsync(string adminId, int id);
        Task<IReadOnlyList<ApplicationDetails>> ListAsync(string adminId);
        Task<ApplicationResult> SubmitAsync(string userId, RestaurantApplicationData data, int? id = null, string? rowVersion = null);
        Task<ApplicationResult> ReviewAsync(string adminId, int id, string rowVersion, bool approve, string? reason);
    }
}
