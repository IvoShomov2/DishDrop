using DishDrop.Core.DTOs.Restaurants;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DishDrop.Core.Services.Restaurants
{
    public class RestaurantMenuService : IRestaurantMenuService
    {
        private const string Conflict = "The data has changed. Reload the page and try again.";
        private const string Restricted = "This account cannot edit the restaurant.";
        private const string Duplicate = "A category with this name already exists.";
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> users;

        public RestaurantMenuService(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            this.db = db;
            this.users = users;
        }

        public async Task<RestaurantMenuDto?> GetMenuAsync(string ownerId)
        {
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == ownerId);
            if (user == null || !await IsEligibleOwnerAsync(user))
            {
                return null;
            }

            var restaurant = await db.Restaurants.AsNoTracking().SingleOrDefaultAsync(restaurant =>
                restaurant.OwnerId == ownerId && restaurant.ApprovalStatus == ApprovalStatus.Approved);
            if (restaurant == null)
            {
                return null;
            }

            var menu = new RestaurantMenuDto
            {
                RestaurantName = restaurant.Name,
                CanEdit = restaurant.IsActive
            };
            var categories = await db.MenuCategories.AsNoTracking()
                .Where(category => category.RestaurantId == restaurant.Id)
                .OrderBy(category => category.DisplayOrder).ThenBy(category => category.Name).ThenBy(category => category.Id)
                .ToListAsync();
            var dishes = await db.Dishes.AsNoTracking()
                .Where(dish => dish.MenuCategory.RestaurantId == restaurant.Id)
                .OrderBy(dish => dish.DisplayOrder).ThenBy(dish => dish.Name).ThenBy(dish => dish.Id)
                .Select(dish => new DishDetailsDto
                {
                    Id = dish.Id,
                    MenuCategoryId = dish.MenuCategoryId,
                    Name = dish.Name,
                    Description = dish.Description,
                    PortionText = dish.PortionText,
                    Price = dish.Price,
                    ImageUrl = dish.ImagePath,
                    DisplayOrder = dish.DisplayOrder,
                    IsActive = dish.IsActive,
                    IsAvailable = dish.IsAvailable,
                    RowVersion = Convert.ToBase64String(dish.RowVersion),
                    HasOrders = dish.OrderItems.Any(),
                    HasCarts = dish.CartItems.Any()
                }).ToListAsync();
            foreach (var category in categories)
            {
                var details = new MenuCategoryDetailsDto
                {
                    Id = category.Id,
                    Name = category.Name,
                    DisplayOrder = category.DisplayOrder,
                    IsActive = category.IsActive
                };
                foreach (var dish in dishes)
                {
                    if (dish.MenuCategoryId == category.Id)
                    {
                        if (IsValidImageUrl(dish.ImageUrl))
                        {
                            dish.DisplayImageUrl = dish.ImageUrl;
                        }
                        details.Dishes.Add(dish);
                    }
                }
                menu.Categories.Add(details);
            }
            return menu;
        }

        public async Task<RestaurantOperationResultDto> CreateCategoryAsync(string ownerId, MenuCategoryInputDto input)
        {
            var name = input.Name?.Trim() ?? "";
            if (name.Length < 2 || name.Length > DataConstants.MenuCategory.NameMaxLength)
            {
                return new RestaurantOperationResultDto(false, "Category name must be 2 to 50 characters.");
            }
            var normalizedName = name.ToUpperInvariant();
            try
            {
                var restaurant = await LoadEditableRestaurantAsync(ownerId);
                if (restaurant == null)
                {
                    return new RestaurantOperationResultDto(false, Restricted);
                }
                if (await db.MenuCategories.AnyAsync(category => category.RestaurantId == restaurant.Id && category.NormalizedName == normalizedName))
                {
                    return new RestaurantOperationResultDto(false, Duplicate);
                }
                var category = new MenuCategory();
                category.RestaurantId = restaurant.Id;
                db.MenuCategories.Add(category);
                category.Name = name;
                category.NormalizedName = normalizedName;
                category.DisplayOrder = input.DisplayOrder;
                category.IsActive = input.IsActive;
                await db.SaveChangesAsync();

                return new RestaurantOperationResultDto(true);
            }
            catch (DbUpdateConcurrencyException)
            {
                return new RestaurantOperationResultDto(false, Conflict);
            }
            catch (DbUpdateException)
            {
                return new RestaurantOperationResultDto(false, "Changes were not saved. Reload the page and try again.");
            }
        }

        public async Task<RestaurantOperationResultDto> EditCategoryAsync(string ownerId, int id, MenuCategoryInputDto input)
        {
            var name = input.Name?.Trim() ?? "";
            if (name.Length < 2 || name.Length > DataConstants.MenuCategory.NameMaxLength)
            {
                return new RestaurantOperationResultDto(false, "Category name must be 2 to 50 characters.");
            }
            var normalizedName = name.ToUpperInvariant();
            try
            {
                var restaurant = await LoadEditableRestaurantAsync(ownerId);
                if (restaurant == null)
                {
                    return new RestaurantOperationResultDto(false, Restricted);
                }
                var category = await db.MenuCategories.SingleOrDefaultAsync(category => category.Id == id && category.RestaurantId == restaurant.Id);
                if (category == null)
                {
                    return new RestaurantOperationResultDto(false, "Category unavailable.");
                }

                if (await db.MenuCategories.AnyAsync(category => category.RestaurantId == restaurant.Id && category.NormalizedName == normalizedName && category.Id != id))
                {
                    return new RestaurantOperationResultDto(false, Duplicate);
                }
                category.Name = name;
                category.NormalizedName = normalizedName;
                category.DisplayOrder = input.DisplayOrder;
                category.IsActive = input.IsActive;
                await db.SaveChangesAsync();

                return new RestaurantOperationResultDto(true);
            }
            catch (DbUpdateConcurrencyException)
            {
                return new RestaurantOperationResultDto(false, Conflict);
            }
            catch (DbUpdateException)
            {
                return new RestaurantOperationResultDto(false, "Changes were not saved. Reload the page and try again.");
            }
        }

        public async Task<RestaurantOperationResultDto> DeleteCategoryAsync(string ownerId, int id)
        {
            try
            {
                var restaurant = await LoadEditableRestaurantAsync(ownerId);
                if (restaurant == null)
                {
                    return new RestaurantOperationResultDto(false, Restricted);
                }
                var category = await db.MenuCategories.SingleOrDefaultAsync(category => category.Id == id && category.RestaurantId == restaurant.Id);
                if (category == null)
                {
                    return new RestaurantOperationResultDto(false, "Category unavailable.");
                }

                if (await db.Dishes.AnyAsync(dish => dish.MenuCategoryId == id))
                {
                    return new RestaurantOperationResultDto(false, "Only empty categories can be deleted. Move or handle inactive dishes too.");
                }
                db.MenuCategories.Remove(category);
                await db.SaveChangesAsync();

                return new RestaurantOperationResultDto(true);
            }
            catch (DbUpdateConcurrencyException)
            {
                return new RestaurantOperationResultDto(false, Conflict);
            }
            catch (DbUpdateException)
            {
                return new RestaurantOperationResultDto(false, "Changes were not saved. Reload the page and try again.");
            }
        }

        public async Task<RestaurantOperationResultDto> CreateDishAsync(string ownerId, DishInputDto input)
        {
            var validationError = ValidateDish(input);
            if (validationError != null)
            {
                return new RestaurantOperationResultDto(false, validationError);
            }
            try
            {
                var restaurant = await LoadEditableRestaurantAsync(ownerId);
                if (restaurant == null)
                {
                    return new RestaurantOperationResultDto(false, Restricted);
                }
                if (!await db.MenuCategories.AnyAsync(category => category.Id == input.MenuCategoryId && category.RestaurantId == restaurant.Id))
                {
                    return new RestaurantOperationResultDto(false, "Choose a category from your restaurant.");
                }
                var dish = new Dish();
                db.Dishes.Add(dish);
                dish.MenuCategoryId = input.MenuCategoryId;
                dish.Name = input.Name.Trim();
                dish.Description = input.Description.Trim();
                dish.PortionText = input.PortionText.Trim();
                dish.Price = input.Price!.Value;
                dish.ImagePath = string.IsNullOrWhiteSpace(input.ImageUrl) ? null : input.ImageUrl.Trim();
                dish.DisplayOrder = input.DisplayOrder;
                dish.IsActive = input.IsActive;
                dish.IsAvailable = input.IsAvailable;
                await db.SaveChangesAsync();

                return new RestaurantOperationResultDto(true);
            }
            catch (DbUpdateConcurrencyException)
            {
                return new RestaurantOperationResultDto(false, Conflict);
            }
            catch (DbUpdateException)
            {
                return new RestaurantOperationResultDto(false, "Changes were not saved. Reload the page and try again.");
            }
        }

        public async Task<RestaurantOperationResultDto> EditDishAsync(string ownerId, int id, string rowVersion, DishInputDto input)
        {
            var validationError = ValidateDish(input);
            if (validationError != null)
            {
                return new RestaurantOperationResultDto(false, validationError);
            }
            try
            {
                var restaurant = await LoadEditableRestaurantAsync(ownerId);
                if (restaurant == null)
                {
                    return new RestaurantOperationResultDto(false, Restricted);
                }
                var dish = await db.Dishes.SingleOrDefaultAsync(dish => dish.Id == id && dish.MenuCategory.RestaurantId == restaurant.Id);
                if (dish == null)
                {
                    return new RestaurantOperationResultDto(false, "Dish unavailable.");
                }

                if (string.IsNullOrWhiteSpace(rowVersion))
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                var submittedVersion = Convert.FromBase64String(rowVersion);
                if (submittedVersion.Length != 8)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                db.Entry(dish).Property(item => item.RowVersion).OriginalValue = submittedVersion;
                if (!await db.MenuCategories.AnyAsync(category => category.Id == input.MenuCategoryId && category.RestaurantId == restaurant.Id))
                {
                    return new RestaurantOperationResultDto(false, "Choose a category from your restaurant.");
                }
                dish.MenuCategoryId = input.MenuCategoryId;
                dish.Name = input.Name.Trim();
                dish.Description = input.Description.Trim();
                dish.PortionText = input.PortionText.Trim();
                dish.Price = input.Price!.Value;
                dish.ImagePath = string.IsNullOrWhiteSpace(input.ImageUrl) ? null : input.ImageUrl.Trim();
                dish.DisplayOrder = input.DisplayOrder;
                dish.IsActive = input.IsActive;
                dish.IsAvailable = input.IsAvailable;
                await db.SaveChangesAsync();

                return new RestaurantOperationResultDto(true);
            }
            catch (FormatException)
            {
                return new RestaurantOperationResultDto(false, Conflict);
            }
            catch (DbUpdateConcurrencyException)
            {
                return new RestaurantOperationResultDto(false, Conflict);
            }
            catch (DbUpdateException)
            {
                return new RestaurantOperationResultDto(false, "Changes were not saved. Reload the page and try again.");
            }
        }

        public async Task<RestaurantOperationResultDto> DeleteDishAsync(string ownerId, int id, string rowVersion)
        {
            try
            {
                var restaurant = await LoadEditableRestaurantAsync(ownerId);
                if (restaurant == null)
                {
                    return new RestaurantOperationResultDto(false, Restricted);
                }
                var dish = await db.Dishes.SingleOrDefaultAsync(dish => dish.Id == id && dish.MenuCategory.RestaurantId == restaurant.Id);
                if (dish == null)
                {
                    return new RestaurantOperationResultDto(false, "Dish unavailable.");
                }

                if (string.IsNullOrWhiteSpace(rowVersion))
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                var submittedVersion = Convert.FromBase64String(rowVersion);
                if (submittedVersion.Length != 8)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                db.Entry(dish).Property(item => item.RowVersion).OriginalValue = submittedVersion;

                if (await db.OrderItems.AnyAsync(item => item.DishId == id))
                {
                    dish.IsActive = false;
                }
                else if (await db.CartItems.AnyAsync(item => item.DishId == id))
                {
                    return new RestaurantOperationResultDto(false, "The dish is in a cart and cannot be deleted. Use Deactivate to preserve the cart.");
                }
                else
                {
                    db.Dishes.Remove(dish);
                }
                await db.SaveChangesAsync();

                return new RestaurantOperationResultDto(true);
            }
            catch (FormatException)
            {
                return new RestaurantOperationResultDto(false, Conflict);
            }
            catch (DbUpdateConcurrencyException)
            {
                return new RestaurantOperationResultDto(false, Conflict);
            }
            catch (DbUpdateException)
            {
                return new RestaurantOperationResultDto(false, "Changes were not saved. Reload the page and try again.");
            }
        }

        public async Task<RestaurantOperationResultDto> DeactivateDishAsync(string ownerId, int id, string rowVersion)
        {
            try
            {
                var restaurant = await LoadEditableRestaurantAsync(ownerId);
                if (restaurant == null)
                {
                    return new RestaurantOperationResultDto(false, Restricted);
                }
                var dish = await db.Dishes.SingleOrDefaultAsync(dish => dish.Id == id && dish.MenuCategory.RestaurantId == restaurant.Id);
                if (dish == null)
                {
                    return new RestaurantOperationResultDto(false, "Dish unavailable.");
                }

                if (string.IsNullOrWhiteSpace(rowVersion))
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                var submittedVersion = Convert.FromBase64String(rowVersion);
                if (submittedVersion.Length != 8)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                db.Entry(dish).Property(item => item.RowVersion).OriginalValue = submittedVersion;
                dish.IsActive = false;
                await db.SaveChangesAsync();

                return new RestaurantOperationResultDto(true);
            }
            catch (FormatException)
            {
                return new RestaurantOperationResultDto(false, Conflict);
            }
            catch (DbUpdateConcurrencyException)
            {
                return new RestaurantOperationResultDto(false, Conflict);
            }
            catch (DbUpdateException)
            {
                return new RestaurantOperationResultDto(false, "Changes were not saved. Reload the page and try again.");
            }
        }

        private async Task<Restaurant?> LoadEditableRestaurantAsync(string ownerId)
        {
            var user = await db.Users.SingleOrDefaultAsync(user => user.Id == ownerId);
            if (user == null)
            {
                return null;
            }

            if (!await IsEligibleOwnerAsync(user))
            {
                return null;
            }
            var restaurant = await db.Restaurants.SingleOrDefaultAsync(restaurant => restaurant.OwnerId == ownerId);
            if (restaurant == null)
            {
                return null;
            }

            if (restaurant.ApprovalStatus != ApprovalStatus.Approved || !restaurant.IsActive)
            {
                return null;
            }
            return restaurant;
        }

        private async Task<bool> IsEligibleOwnerAsync(ApplicationUser user)
        {
            if (!user.IsActive || user.IsBlockPending)
            {
                return false;
            }
            var roles = await users.GetRolesAsync(user);
            if (!roles.Contains(RoleNames.Customer))
            {
                return false;
            }

            if (!roles.Contains(RoleNames.Restaurant))
            {
                return false;
            }

            if (roles.Contains(RoleNames.Admin) || roles.Contains(RoleNames.Courier))
            {
                return false;
            }
            return !await db.CourierProfiles.AnyAsync(profile => profile.UserId == user.Id);
        }

        private static string? ValidateDish(DishInputDto input)
        {
            var name = input.Name?.Trim() ?? "";
            var description = input.Description?.Trim() ?? "";
            var portion = input.PortionText?.Trim() ?? "";
            var image = string.IsNullOrWhiteSpace(input.ImageUrl) ? null : input.ImageUrl.Trim();
            if (name.Length < 2 || name.Length > DataConstants.Dish.NameMaxLength)
            {
                return "Name must be 2 to 100 characters.";
            }
            if (description.Length < 5 || description.Length > DataConstants.Dish.DescriptionMaxLength)
            {
                return "Description must be 5 to 1000 characters.";
            }
            if (portion.Length < 1 || portion.Length > DataConstants.Dish.PortionTextMaxLength)
            {
                return "Portion must be 1 to 50 characters.";
            }
            const string priceError = "Price must be 0.01 to 999.99 EUR with at most two decimal places.";
            if (!input.Price.HasValue)
            {
                return priceError;
            }

            var price = input.Price.Value;
            if (price < 0.01m || price > 999.99m)
            {
                return priceError;
            }

            if (decimal.Round(price, 2) != price)
            {
                return priceError;
            }
            if (image?.Length > DataConstants.Dish.ImagePathMaxLength || !IsValidImageUrl(image))
            {
                return "Enter an HTTP/HTTPS image URL up to 2048 characters or leave it blank.";
            }
            return null;
        }

        private static bool IsValidImageUrl(string? value)
        {
            if (value == null)
            {
                return true;
            }
            return Uri.TryCreate(value, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
        }

    }
}
