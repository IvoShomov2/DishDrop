using DishDrop.Core.DTOs.Catalog;
using DishDrop.Core.DTOs.Restaurants;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace DishDrop.Core.Services.Catalog
{
    public class PublicCatalogService : IPublicCatalogService
    {
        private readonly ApplicationDbContext db;
        private readonly DateTimeOffset? utcNow;
        private readonly TimeZoneInfo sofia;

        // Tests can supply a specific instant; normal requests use the current UTC time.
        public PublicCatalogService(ApplicationDbContext db, DateTimeOffset? utcNow = null)
        {
            this.db = db;
            this.utcNow = utcNow;
            // IANA works on Linux and modern Windows; retain the Windows identifier fallback.
            if (!TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Sofia", out var zone))
            {
                zone = TimeZoneInfo.FindSystemTimeZoneById("FLE Standard Time");
            }
            sofia = zone;
        }

        public async Task<IReadOnlyList<DeliveryDistrictDto>> GetDistrictsAsync()
        {
            return await db.DeliveryAreas.AsNoTracking()
                .Where(area => area.IsActive)
                .OrderBy(area => area.Name)
                .ThenBy(area => area.Id)
                .Select(area => new DeliveryDistrictDto
                {
                    Id = area.Id,
                    Name = area.Name
                })
                .ToListAsync();
        }

        public async Task<DeliveryDistrictDto?> GetActiveDistrictAsync(int districtId)
        {
            return await db.DeliveryAreas.AsNoTracking()
                .Where(area => area.Id == districtId && area.IsActive)
                .Select(area => new DeliveryDistrictDto
                {
                    Id = area.Id,
                    Name = area.Name
                })
                .SingleOrDefaultAsync();
        }

        public async Task<IReadOnlyList<CatalogRestaurantDto>> GetRestaurantsAsync(int districtId, string? search)
        {
            var query = db.Restaurants.AsNoTracking()
                .Where(restaurant => restaurant.ApprovalStatus == ApprovalStatus.Approved)
                .Where(restaurant => restaurant.IsActive)
                .Where(restaurant => restaurant.RestaurantDeliveryAreas.Any(coverage =>
                    coverage.DeliveryAreaId == districtId && coverage.IsActive && coverage.DeliveryArea.IsActive));
            var name = search?.Trim();
            if (!string.IsNullOrEmpty(name))
            {
                query = query.Where(restaurant => restaurant.Name.Contains(name));
            }
            var restaurants = await query
                .Include(restaurant => restaurant.DeliveryArea)
                .Include(restaurant => restaurant.WorkingPeriods)
                .OrderBy(restaurant => restaurant.Name)
                .ThenBy(restaurant => restaurant.Id)
                .ToListAsync();
            var localNow = TimeZoneInfo.ConvertTime(utcNow ?? DateTimeOffset.UtcNow, sofia).DateTime;
            var result = new List<CatalogRestaurantDto>();
            foreach (var restaurant in restaurants)
            {
                result.Add(CreateRestaurantDto(restaurant, localNow));
            }
            return result;
        }

        public async Task<CatalogMenuDto?> GetMenuAsync(int restaurantId, int districtId)
        {
            var restaurant = await db.Restaurants.AsNoTracking()
                .Include(restaurant => restaurant.DeliveryArea)
                .Include(restaurant => restaurant.WorkingPeriods)
                .Where(restaurant => restaurant.Id == restaurantId)
                .Where(restaurant => restaurant.ApprovalStatus == ApprovalStatus.Approved)
                .Where(restaurant => restaurant.IsActive)
                .Where(restaurant => restaurant.RestaurantDeliveryAreas.Any(coverage =>
                    coverage.DeliveryAreaId == districtId && coverage.IsActive && coverage.DeliveryArea.IsActive))
                .SingleOrDefaultAsync();
            if (restaurant == null)
            {
                return null;
            }
            var localNow = TimeZoneInfo.ConvertTime(utcNow ?? DateTimeOffset.UtcNow, sofia).DateTime;
            var menu = new CatalogMenuDto
            {
                Restaurant = CreateRestaurantDto(restaurant, localNow)
            };
            var categories = await db.MenuCategories.AsNoTracking()
                .Where(category => category.RestaurantId == restaurantId && category.IsActive)
                .OrderBy(category => category.DisplayOrder)
                .ThenBy(category => category.Name)
                .ThenBy(category => category.Id)
                .ToListAsync();
            var dishes = await db.Dishes.AsNoTracking()
                .Where(dish => dish.MenuCategory.RestaurantId == restaurantId && dish.MenuCategory.IsActive && dish.IsActive)
                .OrderBy(dish => dish.DisplayOrder)
                .ThenBy(dish => dish.Name)
                .ThenBy(dish => dish.Id)
                .ToListAsync();
            foreach (var category in categories)
            {
                var categoryDto = new CatalogCategoryDto
                {
                    Id = category.Id,
                    Name = category.Name
                };
                foreach (var dish in dishes)
                {
                    if (dish.MenuCategoryId != category.Id)
                    {
                        continue;
                    }
                    categoryDto.Dishes.Add(new CatalogDishDto
                    {
                        Id = dish.Id,
                        Name = dish.Name,
                        Description = dish.Description,
                        PortionText = dish.PortionText,
                        Price = dish.Price,
                        ImageUrl = GetDisplayImageUrl(dish.ImagePath),
                        IsAvailable = dish.IsAvailable
                    });
                }
                menu.Categories.Add(categoryDto);
            }
            return menu;
        }

        private static CatalogRestaurantDto CreateRestaurantDto(Restaurant restaurant, DateTime localNow)
        {
            var period = restaurant.WorkingPeriods.SingleOrDefault(period => period.DayOfWeek == localNow.DayOfWeek);
            var localTime = TimeOnly.FromDateTime(localNow);
            var isOpen = period != null && localTime >= period.OpensAt && localTime < period.ClosesAt;
            var status = "Отворено";
            if (!restaurant.IsAcceptingOrders)
            {
                status = "Временно не приема поръчки";
            }
            else if (!isOpen)
            {
                status = "Затворено";
            }
            var hours = "Днес: почивен ден";
            if (period != null)
            {
                hours = "Днес: " + period.OpensAt.ToString("HH:mm") + " – " + period.ClosesAt.ToString("HH:mm");
            }
            return new CatalogRestaurantDto
            {
                Id = restaurant.Id,
                Name = restaurant.Name,
                Description = restaurant.Description,
                ImageUrl = GetDisplayImageUrl(restaurant.ImagePath),
                DeliveryFee = restaurant.DeliveryFee,
                Address = restaurant.Address,
                District = restaurant.DeliveryArea.Name,
                PhoneNumber = restaurant.PhoneNumber,
                IsOpen = isOpen,
                IsAcceptingOrders = restaurant.IsAcceptingOrders,
                AvailabilityText = status,
                TodayHours = hours
            };
        }

        private static string? GetDisplayImageUrl(string? value)
        {
            if (Uri.TryCreate(value, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
            {
                return value;
            }
            return null;
        }
    }
}
