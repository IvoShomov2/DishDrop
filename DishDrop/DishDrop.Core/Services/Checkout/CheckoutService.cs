using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DishDrop.Core.DTOs.Cart;
using DishDrop.Core.DTOs.Accounts;
using DishDrop.Core.DTOs.Checkout;
using DishDrop.Core.Services.Accounts;
using DishDrop.Core.Services.Cart;
using DishDrop.Core.Services.Catalog;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace DishDrop.Core.Services.Checkout
{
    public class CheckoutService : ICheckoutService
    {
        private readonly ApplicationDbContext db;
        private readonly IAccountService accounts;
        private readonly ICustomerAddressService addresses;
        private readonly ICartService carts;
        private readonly IPublicCatalogService catalog;

        public CheckoutService(ApplicationDbContext db, IAccountService accounts,
            ICustomerAddressService addresses, ICartService carts, IPublicCatalogService catalog)
        {
            this.db = db;
            this.accounts = accounts;
            this.addresses = addresses;
            this.carts = carts;
            this.catalog = catalog;
        }

        public async Task<CheckoutDto?> GetCheckoutAsync(string userId)
        {
            var cart = await carts.GetCartAsync(userId, null);
            if (cart == null)
            {
                return null;
            }

            var profile = await accounts.GetProfileAsync(userId);
            if (profile == null)
            {
                return null;
            }

            return new CheckoutDto
            {
                Cart = cart,
                Addresses = await addresses.GetAddressesAsync(userId),
                Districts = await catalog.GetDistrictsAsync(),
                RecipientName = profile.FirstName + " " + profile.LastName,
                PhoneNumber = profile.PhoneNumber,
                QuoteHash = QuoteHash(cart)
            };
        }

        public async Task<CheckoutResultDto> PlaceOrderAsync(string userId, int addressId, string phone,
            string? note, Guid token, string quoteHash, CustomerAddressInputDto? newAddress = null, bool saveAddress = false)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return new CheckoutResultDto { Error = "Your account cannot place orders." };
            }

            phone = phone?.Trim() ?? "";
            note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            if (phone.Length > 30 || !Regex.IsMatch(phone, @"^\+?(?:[ -]*[0-9]){7,15}[ -]*$"))
            {
                return new CheckoutResultDto { Error = "Enter a valid contact phone number with 7–15 digits." };
            }
            if (note?.Length > 500 || addressId < 0 || (addressId == 0) != (newAddress != null) || (saveAddress && newAddress == null) || token == Guid.Empty || string.IsNullOrEmpty(quoteHash))
            {
                return new CheckoutResultDto { Error = "Check your delivery details and try again." };
            }

            var requestHash = newAddress == null
                ? Hash(JsonSerializer.Serialize(new { addressId, phone, note, quoteHash }))
                : Hash(JsonSerializer.Serialize(new { addressId, phone, note, quoteHash, newAddress, saveAddress }));
            var existing = await FindOrderAsync(userId, token, requestHash);
            if (existing != null)
            {
                return existing;
            }

            CustomerAddressDto? address;
            if (newAddress != null)
            {
                var error = await addresses.ValidateAddressAsync(newAddress);
                if (error != null)
                {
                    return new CheckoutResultDto { Error = error };
                }
                var district = await catalog.GetActiveDistrictAsync(newAddress.DeliveryAreaId);
                if (district == null)
                {
                    return new CheckoutResultDto { Error = "Choose an active Sofia district." };
                }
                address = new CustomerAddressDto
                {
                    DeliveryAreaId = district.Id,
                    DistrictName = district.Name,
                    StreetAddress = newAddress.StreetAddress,
                    Entrance = newAddress.Entrance,
                    Floor = newAddress.Floor,
                    Apartment = newAddress.Apartment,
                    DeliveryInstructions = newAddress.DeliveryInstructions
                };
            }
            else
            {
                address = await addresses.GetAddressAsync(userId, addressId);
                if (address == null || !address.IsDistrictActive || string.IsNullOrWhiteSpace(address.StreetAddress)
                    || address.StreetAddress.Trim().Length < 5 || address.StreetAddress.Length > 200)
                {
                    return new CheckoutResultDto { Error = "Choose one of your valid saved addresses in an active district." };
                }
            }

            var cart = await db.Carts.Include(c => c.Restaurant).Include(c => c.Items)
                .ThenInclude(i => i.Dish).ThenInclude(d => d.MenuCategory)
                .SingleOrDefaultAsync(c => c.UserId == userId);
            if (cart == null || cart.Restaurant == null || cart.Items.Count == 0)
            {
                return await FindOrderAsync(userId, token, requestHash)
                    ?? new CheckoutResultDto { Error = "Your cart is empty." };
            }

            var restaurant = cart.Restaurant;
            var menu = await catalog.GetMenuAsync(restaurant.Id, address.DeliveryAreaId);
            if (menu == null || !menu.Restaurant.IsOpen || !menu.Restaurant.IsAcceptingOrders)
            {
                return new CheckoutResultDto { Error = "The restaurant cannot accept an order for this address right now." };
            }

            var current = new CartDto
            {
                RestaurantId = restaurant.Id,
                RowVersion = Convert.ToBase64String(cart.RowVersion),
                DeliveryFee = menu.Restaurant.DeliveryFee
            };
            foreach (var item in cart.Items)
            {
                var dish = menu.Categories.SelectMany(c => c.Dishes).SingleOrDefault(d => d.Id == item.DishId);
                if (dish == null || !dish.IsAvailable || item.Quantity < 1 || item.Quantity > 99)
                {
                    return new CheckoutResultDto { Error = "A dish is unavailable or has an invalid quantity. Review your cart." };
                }
                current.Items.Add(new CartItemDto
                {
                    Id = item.Id, DishId = item.DishId, Name = dish.Name,
                    Quantity = item.Quantity, UnitPrice = dish.Price
                });
            }

            if (current.Items.Select(i => i.DishId).Distinct().Count() != current.Items.Count)
            {
                return new CheckoutResultDto { Error = "Your cart contains duplicate lines. Review your cart." };
            }
            if (QuoteHash(current) != quoteHash)
            {
                return new CheckoutResultDto { Error = "Your cart or prices have changed. Review the updated total and confirm again." };
            }

            var profile = await accounts.GetProfileAsync(userId);
            if (profile == null || string.IsNullOrWhiteSpace(profile.FirstName) || string.IsNullOrWhiteSpace(profile.LastName))
            {
                return new CheckoutResultDto { Error = "Complete your account profile before ordering." };
            }

            var now = DateTime.UtcNow;
            var order = new Order
            {
                OrderNumber = "DD-" + token.ToString("N").ToUpperInvariant(),
                CustomerId = userId,
                RestaurantId = restaurant.Id,
                Status = OrderStatus.New,
                Subtotal = current.Subtotal,
                DeliveryFee = current.DeliveryFee,
                TotalAmount = current.Total,
                CurrencyCode = "EUR",
                CustomerNote = note,
                CreatedAtUtc = now,
                CheckoutToken = token,
                CheckoutRequestHash = requestHash,
                RestaurantNameSnapshot = restaurant.Name,
                PickupCitySnapshot = "Sofia",
                PickupAddressSnapshot = restaurant.Address,
                PickupPhoneSnapshot = restaurant.PhoneNumber,
                DeliveryAddress = new OrderDeliveryAddress
                {
                    DeliveryAreaId = address.DeliveryAreaId,
                    RecipientName = profile.FirstName + " " + profile.LastName,
                    PhoneNumber = phone,
                    CityName = "Sofia",
                    AreaName = address.DistrictName,
                    StreetAddress = address.StreetAddress,
                    Entrance = address.Entrance,
                    Floor = address.Floor,
                    Apartment = address.Apartment,
                    DeliveryInstructions = address.DeliveryInstructions
                }
            };
            foreach (var item in current.Items)
            {
                order.Items.Add(new OrderItem
                {
                    DishId = item.DishId, DishName = item.Name, Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice, LineTotal = item.LineTotal
                });
            }
            order.StatusHistory.Add(new OrderStatusHistory
            {
                ToStatus = OrderStatus.New, ChangedByUserId = userId, ChangedAtUtc = now, Reason = "Order placed."
            });
            order.Payments.Add(new Payment
            {
                Method = PaymentMethod.CashOnDelivery, Status = PaymentStatus.Pending,
                Amount = order.TotalAmount, CurrencyCode = "EUR"
            });
            var delivery = new Delivery
            {
                DeliveryAreaId = address.DeliveryAreaId, Status = DeliveryStatus.AwaitingCourier, CreatedAtUtc = now
            };
            delivery.StatusHistory.Add(new DeliveryStatusHistory
            {
                ToStatus = DeliveryStatus.AwaitingCourier, ChangedByUserId = userId,
                ChangedAtUtc = now, Reason = "Delivery created with order."
            });
            order.Deliveries.Add(delivery);
            if (saveAddress && newAddress != null)
            {
                // Stage the address in the same context so the order, address and cart commit together.
                var error = await addresses.StageAddressAsync(userId, newAddress);
                if (error != null)
                {
                    return new CheckoutResultDto { Error = error };
                }
            }
            db.Orders.Add(order);
            db.CartItems.RemoveRange(cart.Items);
            cart.RestaurantId = null;
            cart.UpdatedAtUtc = now;
            // Cart.RowVersion prevents even distinct checkout tokens from consuming the same cart twice.
            db.Entry(cart).Property(c => c.UpdatedAtUtc).IsModified = true;

            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return await FindOrderAsync(userId, token, requestHash)
                    ?? new CheckoutResultDto { Error = "The order could not be saved. Review your cart and try again." };
            }

            return new CheckoutResultDto { OrderNumber = order.OrderNumber };
        }

        public async Task<string?> GetConfirmationAsync(string userId, string orderNumber)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return null;
            }
            return await db.Orders.AsNoTracking().Where(o => o.CustomerId == userId && o.OrderNumber == orderNumber)
                .Select(o => o.OrderNumber).SingleOrDefaultAsync();
        }

        private async Task<CheckoutResultDto?> FindOrderAsync(string userId, Guid token, string requestHash)
        {
            var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.CheckoutToken == token);
            if (order == null)
            {
                return null;
            }
            if (order.CustomerId != userId || order.CheckoutRequestHash != requestHash)
            {
                return new CheckoutResultDto { Error = "This checkout request has already been used." };
            }

            return new CheckoutResultDto { OrderNumber = order.OrderNumber };
        }

        private static string QuoteHash(CartDto cart)
        {
            return Hash(JsonSerializer.Serialize(new
            {
                cart.RestaurantId, cart.RowVersion, cart.DeliveryFee,
                Items = cart.Items.OrderBy(i => i.Id).Select(i => new { i.Id, i.DishId, i.Quantity, i.UnitPrice })
            }));
        }

        private static string Hash(string value)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
        }
    }
}
