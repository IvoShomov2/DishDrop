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
        private const string Conflict = "Данните са променени. Презаредете страницата и опитайте отново.";
        private const string Restricted = "Ресторантът не е достъпен за редакция от този акаунт.";
        private const string Duplicate = "Вече има категория с това име в ресторанта.";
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
                return new RestaurantOperationResultDto(false, "Името на категорията трябва да е от 2 до 50 знака.");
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
                return new RestaurantOperationResultDto(false, "Промените не са запазени. Презаредете страницата и опитайте отново.");
            }
        }

        public async Task<RestaurantOperationResultDto> EditCategoryAsync(string ownerId, int id, MenuCategoryInputDto input)
        {
            var name = input.Name?.Trim() ?? "";
            if (name.Length < 2 || name.Length > DataConstants.MenuCategory.NameMaxLength)
            {
                return new RestaurantOperationResultDto(false, "Името на категорията трябва да е от 2 до 50 знака.");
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
                    return new RestaurantOperationResultDto(false, "Категорията не е достъпна.");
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
                return new RestaurantOperationResultDto(false, "Промените не са запазени. Презаредете страницата и опитайте отново.");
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
                    return new RestaurantOperationResultDto(false, "Категорията не е достъпна.");
                }

                if (await db.Dishes.AnyAsync(dish => dish.MenuCategoryId == id))
                {
                    return new RestaurantOperationResultDto(false, "Изтрива се само празна категория. Преместете или обработете и неактивните ястия.");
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
                return new RestaurantOperationResultDto(false, "Промените не са запазени. Презаредете страницата и опитайте отново.");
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
                    return new RestaurantOperationResultDto(false, "Изберете категория от своя ресторант.");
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
                return new RestaurantOperationResultDto(false, "Промените не са запазени. Презаредете страницата и опитайте отново.");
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
                    return new RestaurantOperationResultDto(false, "Ястието не е достъпно.");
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
                    return new RestaurantOperationResultDto(false, "Изберете категория от своя ресторант.");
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
                return new RestaurantOperationResultDto(false, "Промените не са запазени. Презаредете страницата и опитайте отново.");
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
                    return new RestaurantOperationResultDto(false, "Ястието не е достъпно.");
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
                    return new RestaurantOperationResultDto(false, "Ястието е в количка и не може да се изтрие. Използвайте „Деактивиране“; количката ще се запази.");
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
                return new RestaurantOperationResultDto(false, "Промените не са запазени. Презаредете страницата и опитайте отново.");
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
                    return new RestaurantOperationResultDto(false, "Ястието не е достъпно.");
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
                return new RestaurantOperationResultDto(false, "Промените не са запазени. Презаредете страницата и опитайте отново.");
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
                return "Името трябва да е от 2 до 100 знака.";
            }
            if (description.Length < 5 || description.Length > DataConstants.Dish.DescriptionMaxLength)
            {
                return "Описанието трябва да е от 5 до 1000 знака.";
            }
            if (portion.Length < 1 || portion.Length > DataConstants.Dish.PortionTextMaxLength)
            {
                return "Порцията трябва да е от 1 до 50 знака.";
            }
            const string priceError = "Цената трябва да е от 0.01 до 999.99 EUR с най-много два знака след десетичната запетая.";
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
                return "Въведете HTTP/HTTPS адрес за снимката до 2048 знака или оставете полето празно.";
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
