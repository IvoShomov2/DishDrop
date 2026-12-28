using DishDrop.Core.DTOs.Cart;
using DishDrop.Core.Services.Accounts;
using DishDrop.Core.Services.Catalog;
using DishDrop.Data;
using DishDrop.Data.Entities;
using Microsoft.EntityFrameworkCore;
using ShoppingCart = DishDrop.Data.Entities.Cart;

namespace DishDrop.Core.Services.Cart
{
    public class CartService : ICartService
    {
        private const string AccessError = "Your account cannot manage a shopping cart.";
        private const string ChangedError = "Your cart has changed. Review it and try again.";
        private const string SaveError = "The cart could not be saved. Review it and try again.";
        private readonly ApplicationDbContext db;
        private readonly IAccountService accounts;
        private readonly IPublicCatalogService catalog;

        public CartService(ApplicationDbContext db, IAccountService accounts, IPublicCatalogService catalog)
        {
            this.db = db;
            this.accounts = accounts;
            this.catalog = catalog;
        }

        public async Task<int?> GetItemCountAsync(string userId)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return null;
            }

            return await db.CartItems.AsNoTracking()
                .Where(item => item.Cart.UserId == userId)
                .SumAsync(item => item.Quantity);
        }

        public async Task<CartDto?> GetCartAsync(string userId, int? districtId)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return null;
            }

            var cart = await db.Carts.AsNoTracking()
                .Include(cart => cart.Restaurant)
                .Include(cart => cart.Items)
                    .ThenInclude(item => item.Dish)
                    .ThenInclude(dish => dish.MenuCategory)
                .SingleOrDefaultAsync(cart => cart.UserId == userId);

            var result = new CartDto();
            if (cart == null || cart.Items.Count == 0)
            {
                return result;
            }

            result.RestaurantId = cart.RestaurantId;
            result.RestaurantName = cart.Restaurant?.Name;
            result.RowVersion = Convert.ToBase64String(cart.RowVersion);
            result.DeliveryFee = cart.Restaurant?.DeliveryFee ?? 0;

            if (!districtId.HasValue)
            {
                result.AvailabilityMessage = "Choose a delivery address before adding more dishes.";
            }
            else if (!cart.RestaurantId.HasValue)
            {
                result.AvailabilityMessage = "This cart has no restaurant. Remove its items or clear it.";
            }
            else
            {
                var menu = await catalog.GetMenuAsync(cart.RestaurantId.Value, districtId.Value);
                result.CanViewMenu = menu != null;
                if (menu == null)
                {
                    result.AvailabilityMessage = "This restaurant is unavailable for your selected delivery district.";
                }
                else if (!menu.Restaurant.IsOpen || !menu.Restaurant.IsAcceptingOrders)
                {
                    result.AvailabilityMessage = "This restaurant is currently not accepting orders.";
                }
            }

            foreach (var item in cart.Items.OrderBy(item => item.Id))
            {
                string? imageUrl = null;
                if (Uri.TryCreate(item.Dish.ImagePath, UriKind.Absolute, out var uri)
                    && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                {
                    imageUrl = item.Dish.ImagePath;
                }

                var available = item.Dish.IsActive && item.Dish.IsAvailable && item.Dish.MenuCategory.IsActive
                    && item.Dish.MenuCategory.RestaurantId == cart.RestaurantId;
                result.Items.Add(new CartItemDto
                {
                    Id = item.Id,
                    DishId = item.DishId,
                    Name = item.Dish.Name,
                    ImageUrl = imageUrl,
                    UnitPrice = item.Dish.Price,
                    Quantity = item.Quantity,
                    CanIncrease = available && result.AvailabilityMessage == null && item.Quantity < 99,
                    AvailabilityMessage = available ? null : "This dish is unavailable. You can remove it from your cart."
                });
            }

            return result;
        }

        public async Task<CartChangeResultDto> AddDishAsync(string userId, int dishId, int restaurantId, int? districtId)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return new CartChangeResultDto { Error = AccessError };
            }

            var error = await ValidateDishAsync(dishId, restaurantId, districtId);
            if (error != null)
            {
                return new CartChangeResultDto { Error = error };
            }

            var cart = await LoadCartAsync(userId);
            if (cart != null && cart.Items.Count > 0 && cart.RestaurantId != restaurantId)
            {
                var newName = await db.Restaurants.Where(restaurant => restaurant.Id == restaurantId)
                    .Select(restaurant => restaurant.Name).SingleOrDefaultAsync();
                if (newName == null)
                {
                    return new CartChangeResultDto { Error = "This restaurant is no longer available." };
                }

                return new CartChangeResultDto
                {
                    RequiresReplacement = true,
                    CurrentRestaurantName = cart.Restaurant?.Name,
                    NewRestaurantName = newName,
                    RowVersion = Convert.ToBase64String(cart.RowVersion)
                };
            }

            if (cart == null)
            {
                cart = new ShoppingCart { UserId = userId, RestaurantId = restaurantId };
                db.Carts.Add(cart);
            }

            cart.RestaurantId = restaurantId;
            var item = cart.Items.FirstOrDefault(item => item.DishId == dishId);
            if (item == null)
            {
                cart.Items.Add(new CartItem { DishId = dishId, Quantity = 1 });
            }
            else if (item.Quantity >= 99)
            {
                return new CartChangeResultDto { Error = "A dish can have at most 99 portions." };
            }
            else
            {
                item.Quantity++;
            }

            return new CartChangeResultDto { Error = await SaveCartAsync(cart) };
        }

        public async Task<string?> ReplaceCartAsync(string userId, int dishId, int restaurantId, int? districtId, string rowVersion)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return AccessError;
            }

            var error = await ValidateDishAsync(dishId, restaurantId, districtId);
            if (error != null)
            {
                return error;
            }

            var cart = await LoadCartAsync(userId);
            if (cart == null || cart.Items.Count == 0 || cart.RestaurantId == restaurantId
                || !MatchesVersion(cart, rowVersion))
            {
                return ChangedError;
            }

            db.CartItems.RemoveRange(cart.Items);
            cart.Items.Clear();
            cart.RestaurantId = restaurantId;
            cart.Items.Add(new CartItem { DishId = dishId, Quantity = 1 });
            return await SaveCartAsync(cart);
        }

        public async Task<string?> UpdateQuantityAsync(string userId, int itemId, int quantity, int? districtId, string rowVersion)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return AccessError;
            }
            if (quantity < 1 || quantity > 99)
            {
                return "Quantity must be between 1 and 99.";
            }

            var cart = await LoadCartAsync(userId);
            var item = cart?.Items.SingleOrDefault(item => item.Id == itemId);
            if (cart == null || item == null || !MatchesVersion(cart, rowVersion))
            {
                return ChangedError;
            }

            if (quantity > item.Quantity)
            {
                if (!cart.RestaurantId.HasValue)
                {
                    return ChangedError;
                }
                var error = await ValidateDishAsync(item.DishId, cart.RestaurantId.Value, districtId);
                if (error != null)
                {
                    return error;
                }
            }

            item.Quantity = quantity;
            return await SaveCartAsync(cart);
        }

        public async Task<string?> RemoveItemAsync(string userId, int itemId, string rowVersion)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return AccessError;
            }

            var cart = await LoadCartAsync(userId);
            var item = cart?.Items.SingleOrDefault(item => item.Id == itemId);
            if (cart == null || item == null || !MatchesVersion(cart, rowVersion))
            {
                return ChangedError;
            }

            db.CartItems.Remove(item);
            cart.Items.Remove(item);
            if (cart.Items.Count == 0)
            {
                cart.RestaurantId = null;
            }

            return await SaveCartAsync(cart);
        }

        public async Task<string?> ClearCartAsync(string userId, string rowVersion)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return AccessError;
            }

            var cart = await LoadCartAsync(userId);
            if (cart == null || !MatchesVersion(cart, rowVersion))
            {
                return ChangedError;
            }

            db.CartItems.RemoveRange(cart.Items);
            cart.Items.Clear();
            cart.RestaurantId = null;
            return await SaveCartAsync(cart);
        }

        private async Task<ShoppingCart?> LoadCartAsync(string userId)
        {
            return await db.Carts.Include(cart => cart.Items)
                .Include(cart => cart.Restaurant)
                .SingleOrDefaultAsync(cart => cart.UserId == userId);
        }

        private static bool MatchesVersion(ShoppingCart cart, string rowVersion)
        {
            return Convert.ToBase64String(cart.RowVersion) == rowVersion;
        }

        private async Task<string?> ValidateDishAsync(int dishId, int restaurantId, int? districtId)
        {
            if (!districtId.HasValue)
            {
                return "Choose a delivery address before adding dishes.";
            }

            var menu = await catalog.GetMenuAsync(restaurantId, districtId.Value);
            if (menu == null)
            {
                return "This restaurant is unavailable for your selected delivery district.";
            }
            if (!menu.Restaurant.IsOpen || !menu.Restaurant.IsAcceptingOrders)
            {
                return "This restaurant is currently not accepting orders.";
            }

            foreach (var category in menu.Categories)
            {
                if (category.Dishes.Any(dish => dish.Id == dishId && dish.IsAvailable))
                {
                    return null;
                }
            }

            return "This dish is no longer available from the selected restaurant.";
        }

        private async Task<string?> SaveCartAsync(ShoppingCart cart)
        {
            cart.UpdatedAtUtc = DateTime.UtcNow;
            if (db.Entry(cart).State != EntityState.Added)
            {
                // Every item mutation advances the parent rowversion. EF saves the parent and items atomically.
                db.Entry(cart).Property(cart => cart.UpdatedAtUtc).IsModified = true;
            }

            try
            {
                await db.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateConcurrencyException)
            {
                return ChangedError;
            }
            catch (DbUpdateException)
            {
                return SaveError;
            }
        }
    }
}
