using System.Data;
using DishDrop.Core.DTOs.Restaurants;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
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
                RowVersion = Convert.ToBase64String(restaurant.RowVersion),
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

        public async Task<RestaurantOperationResultDto> CreateCategoryAsync(string ownerId, string restaurantVersion, MenuCategoryInputDto input)
        {
            var name = input.Name?.Trim() ?? "";
            if (name.Length < 2 || name.Length > DataConstants.MenuCategory.NameMaxLength)
            {
                return new RestaurantOperationResultDto(false, "Името на категорията трябва да е от 2 до 50 знака.");
            }
            var normalizedName = name.ToUpperInvariant();
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var restaurant = await LoadEditableRestaurantAsync(ownerId);
                if (restaurant == null)
                {
                    return new RestaurantOperationResultDto(false, Restricted);
                }
                if (await db.MenuCategories.AnyAsync(category => category.RestaurantId == restaurant.Id && category.NormalizedName == normalizedName))
                {
                    return new RestaurantOperationResultDto(false, Duplicate);
                }
                if (Convert.ToBase64String(restaurant.RowVersion) != restaurantVersion)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                var category = new MenuCategory();
                category.RestaurantId = restaurant.Id;
                db.MenuCategories.Add(category);
                category.Name = name;
                category.NormalizedName = normalizedName;
                category.DisplayOrder = input.DisplayOrder;
                category.IsActive = input.IsActive;
                // Advance the aggregate version so category forms and other restaurant edits detect stale data.
                db.Entry(restaurant).Property(restaurant => restaurant.Name).IsModified = true;
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new RestaurantOperationResultDto(true);
            }
            catch (Exception exception) when (IsControlledFailure(exception))
            {
                db.ChangeTracker.Clear();
                return new RestaurantOperationResultDto(false, FailureMessage(exception));
            }
        }

        public async Task<RestaurantOperationResultDto> EditCategoryAsync(string ownerId, int id, string restaurantVersion, MenuCategoryInputDto input)
        {
            var name = input.Name?.Trim() ?? "";
            if (name.Length < 2 || name.Length > DataConstants.MenuCategory.NameMaxLength)
            {
                return new RestaurantOperationResultDto(false, "Името на категорията трябва да е от 2 до 50 знака.");
            }
            var normalizedName = name.ToUpperInvariant();
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var restaurant = await LoadEditableRestaurantAsync(ownerId);
                if (restaurant == null)
                {
                    return new RestaurantOperationResultDto(false, Restricted);
                }
                if (Convert.ToBase64String(restaurant.RowVersion) != restaurantVersion)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                var category = await db.MenuCategories.SingleOrDefaultAsync(category => category.Id == id && category.RestaurantId == restaurant.Id);
                if (category == null)
                {
                    return new RestaurantOperationResultDto(false, "Категорията не е достъпна.");
                }
                await db.Entry(category).ReloadAsync();
                if (await db.MenuCategories.AnyAsync(category => category.RestaurantId == restaurant.Id && category.NormalizedName == normalizedName && category.Id != id))
                {
                    return new RestaurantOperationResultDto(false, Duplicate);
                }
                category.Name = name;
                category.NormalizedName = normalizedName;
                category.DisplayOrder = input.DisplayOrder;
                category.IsActive = input.IsActive;
                // Advance the aggregate version so category forms and other restaurant edits detect stale data.
                db.Entry(restaurant).Property(restaurant => restaurant.Name).IsModified = true;
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new RestaurantOperationResultDto(true);
            }
            catch (Exception exception) when (IsControlledFailure(exception))
            {
                db.ChangeTracker.Clear();
                return new RestaurantOperationResultDto(false, FailureMessage(exception));
            }
        }

        public async Task<RestaurantOperationResultDto> DeleteCategoryAsync(string ownerId, int id, string restaurantVersion)
        {
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var restaurant = await LoadEditableRestaurantAsync(ownerId);
                if (restaurant == null)
                {
                    return new RestaurantOperationResultDto(false, Restricted);
                }
                if (Convert.ToBase64String(restaurant.RowVersion) != restaurantVersion)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                var category = await db.MenuCategories.SingleOrDefaultAsync(category => category.Id == id && category.RestaurantId == restaurant.Id);
                if (category == null)
                {
                    return new RestaurantOperationResultDto(false, "Категорията не е достъпна.");
                }
                // Serializable protects this reference check until deletion commits; inactive dishes also count.
                if (await db.Dishes.AnyAsync(dish => dish.MenuCategoryId == id))
                {
                    return new RestaurantOperationResultDto(false, "Изтрива се само празна категория. Преместете или обработете и неактивните ястия.");
                }
                db.MenuCategories.Remove(category);
                // Advance the aggregate version so category forms and other restaurant edits detect stale data.
                db.Entry(restaurant).Property(restaurant => restaurant.Name).IsModified = true;
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new RestaurantOperationResultDto(true);
            }
            catch (Exception exception) when (IsControlledFailure(exception))
            {
                db.ChangeTracker.Clear();
                return new RestaurantOperationResultDto(false, FailureMessage(exception));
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
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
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
                // Advance the aggregate version so category forms and other restaurant edits detect stale data.
                db.Entry(restaurant).Property(restaurant => restaurant.Name).IsModified = true;
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new RestaurantOperationResultDto(true);
            }
            catch (Exception exception) when (IsControlledFailure(exception))
            {
                db.ChangeTracker.Clear();
                return new RestaurantOperationResultDto(false, FailureMessage(exception));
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
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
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
                await db.Entry(dish).ReloadAsync();
                if (Convert.ToBase64String(dish.RowVersion) != rowVersion)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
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
                // Advance the aggregate version so category forms and other restaurant edits detect stale data.
                db.Entry(restaurant).Property(restaurant => restaurant.Name).IsModified = true;
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new RestaurantOperationResultDto(true);
            }
            catch (Exception exception) when (IsControlledFailure(exception))
            {
                db.ChangeTracker.Clear();
                return new RestaurantOperationResultDto(false, FailureMessage(exception));
            }
        }

        public async Task<RestaurantOperationResultDto> DeleteDishAsync(string ownerId, int id, string rowVersion)
        {
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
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
                await db.Entry(dish).ReloadAsync();
                if (Convert.ToBase64String(dish.RowVersion) != rowVersion)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                // Hold reference/range locks until commit: a concurrent cart/order insert must not be lost.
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
                // Advance the aggregate version so category forms and other restaurant edits detect stale data.
                db.Entry(restaurant).Property(restaurant => restaurant.Name).IsModified = true;
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new RestaurantOperationResultDto(true);
            }
            catch (Exception exception) when (IsControlledFailure(exception))
            {
                db.ChangeTracker.Clear();
                return new RestaurantOperationResultDto(false, FailureMessage(exception));
            }
        }

        public async Task<RestaurantOperationResultDto> DeactivateDishAsync(string ownerId, int id, string rowVersion)
        {
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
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
                await db.Entry(dish).ReloadAsync();
                if (Convert.ToBase64String(dish.RowVersion) != rowVersion)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                dish.IsActive = false;
                // Advance the aggregate version so category forms and other restaurant edits detect stale data.
                db.Entry(restaurant).Property(restaurant => restaurant.Name).IsModified = true;
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new RestaurantOperationResultDto(true);
            }
            catch (Exception exception) when (IsControlledFailure(exception))
            {
                db.ChangeTracker.Clear();
                return new RestaurantOperationResultDto(false, FailureMessage(exception));
            }
        }

        // Same lock order as restaurant management: owner, then restaurant. Serializes edits and live eligibility checks.
        private async Task<Restaurant?> LoadEditableRestaurantAsync(string ownerId)
        {
            var user = await db.Users.FromSqlInterpolated($"SELECT * FROM AspNetUsers WITH (UPDLOCK) WHERE Id={ownerId}").SingleOrDefaultAsync();
            if (user == null)
            {
                return null;
            }
            await db.Entry(user).ReloadAsync();
            if (!await IsEligibleOwnerAsync(user))
            {
                return null;
            }
            var restaurant = await db.Restaurants.FromSqlInterpolated($"SELECT * FROM Restaurant WITH (UPDLOCK) WHERE OwnerId={ownerId}").SingleOrDefaultAsync();
            if (restaurant == null)
            {
                return null;
            }
            await db.Entry(restaurant).ReloadAsync();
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
            if (!roles.Contains(RoleNames.Customer) || !roles.Contains(RoleNames.Restaurant)
                || roles.Contains(RoleNames.Admin) || roles.Contains(RoleNames.Courier))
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
            if (!input.Price.HasValue || input.Price < 0.01m || input.Price > 999.99m || decimal.Round(input.Price.Value, 2) != input.Price.Value)
            {
                return "Цената трябва да е от 0.01 до 999.99 EUR с най-много два знака след десетичната запетая.";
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

        private static bool IsControlledFailure(Exception exception)
        {
            if (exception is DbUpdateException)
            {
                return true;
            }
            // EF can wrap a deadlock in InvalidOperationException; inspect its SQL cause as well.
            for (Exception? error = exception; error != null; error = error.InnerException)
            {
                if (error is SqlException { Number: 1205 })
                {
                    return true;
                }
            }
            return false;
        }

        private static string FailureMessage(Exception exception)
        {
            if (exception is DbUpdateConcurrencyException)
            {
                return Conflict;
            }
            for (Exception? error = exception; error != null; error = error.InnerException)
            {
                if (error is SqlException sql)
                {
                    if ((sql.Number == 2601 || sql.Number == 2627)
                        && sql.Message.Contains("IX_MenuCategory_RestaurantId_NormalizedName", StringComparison.Ordinal))
                    {
                        return Duplicate;
                    }
                    if (sql.Number == 1205)
                    {
                        return Conflict;
                    }
                    if (sql.Number == 547)
                    {
                        return "Има свързани записи. Данните са запазени; презаредете и използвайте деактивиране за ястие.";
                    }
                }
            }
            return "Промените не са запазени. Презаредете страницата и опитайте отново.";
        }
    }
}
