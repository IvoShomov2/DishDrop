using DishDrop.Core.DTOs.Orders;
using DishDrop.Core.Services.Accounts;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace DishDrop.Core.Services.Orders
{
    public class CustomerOrderService : ICustomerOrderService
    {
        private readonly ApplicationDbContext db;
        private readonly IAccountService accounts;

        public CustomerOrderService(ApplicationDbContext db, IAccountService accounts)
        {
            this.db = db;
            this.accounts = accounts;
        }

        public async Task<List<OrderSummaryDto>?> GetOrdersAsync(string userId)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return null;
            }

            return await db.Orders.AsNoTracking().Where(o => o.CustomerId == userId)
                .OrderByDescending(o => o.CreatedAtUtc).ThenByDescending(o => o.Id)
                .Select(o => new OrderSummaryDto
                {
                    Id = o.Id,
                    OrderNumber = o.OrderNumber,
                    RestaurantName = o.RestaurantNameSnapshot,
                    CreatedAtUtc = o.CreatedAtUtc,
                    Total = o.TotalAmount,
                    Currency = o.CurrencyCode,
                    Status = o.Status,
                    PaymentStatus = o.Payments.Select(p => (PaymentStatus?)p.Status).SingleOrDefault(),
                    ItemCount = o.Items.Sum(i => i.Quantity)
                }).ToListAsync();
        }

        public async Task<OrderDetailsDto?> GetDetailsAsync(string userId, int id)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return null;
            }

            var order = await db.Orders.AsNoTracking()
                .Include(o => o.Items).Include(o => o.DeliveryAddress)
                .Include(o => o.Payments).Include(o => o.Deliveries)
                .Include(o => o.StatusHistory).AsSingleQuery()
                .SingleOrDefaultAsync(o => o.Id == id && o.CustomerId == userId);
            if (order == null)
            {
                return null;
            }

            var address = order.DeliveryAddress;
            var result = new OrderDetailsDto
            {
                Summary = new OrderSummaryDto
                {
                    Id = order.Id,
                    OrderNumber = order.OrderNumber,
                    RestaurantName = order.RestaurantNameSnapshot,
                    CreatedAtUtc = order.CreatedAtUtc,
                    Total = order.TotalAmount,
                    Currency = order.CurrencyCode,
                    Status = order.Status,
                    PaymentStatus = order.Payments.SingleOrDefault()?.Status,
                    ItemCount = order.Items.Sum(i => i.Quantity)
                },
                Subtotal = order.Subtotal,
                DeliveryFee = order.DeliveryFee,
                RecipientName = address?.RecipientName,
                PhoneNumber = address?.PhoneNumber,
                Address = address == null ? null : address.StreetAddress + ", " + address.AreaName + ", " + address.CityName,
                Entrance = address?.Entrance,
                Floor = address?.Floor,
                Apartment = address?.Apartment,
                Building = address?.Building,
                DeliveryInstructions = address?.DeliveryInstructions,
                Note = order.CustomerNote,
                RowVersion = Convert.ToBase64String(order.RowVersion),
                CanCancel = CanCancel(order)
            };

            foreach (var item in order.Items.OrderBy(i => i.Id))
            {
                result.Items.Add(new OrderLineDto
                {
                    DishName = item.DishName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    LineTotal = item.LineTotal
                });
            }

            foreach (var entry in order.StatusHistory.OrderBy(h => h.ChangedAtUtc).ThenBy(h => h.Id))
            {
                result.History.Add(new OrderHistoryDto
                {
                    Status = OrderSummaryDto.GetStatusText(entry.ToStatus),
                    ChangedAtUtc = entry.ChangedAtUtc,
                    Reason = entry.Reason
                });
            }
            return result;
        }

        public async Task<string?> CancelAsync(string userId, int id, string reason, string rowVersion)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return "Your account cannot cancel orders.";
            }

            reason = reason?.Trim() ?? "";
            if (reason.Length < 3 || reason.Length > 500)
            {
                return "Enter a cancellation reason between 3 and 500 characters.";
            }

            var order = await db.Orders.Include(o => o.Payments).Include(o => o.Deliveries)
                .SingleOrDefaultAsync(o => o.Id == id && o.CustomerId == userId);
            if (order == null || !CanCancel(order))
            {
                return "This order cannot be cancelled.";
            }
            if (Convert.ToBase64String(order.RowVersion) != rowVersion)
            {
                return "The order has changed. Review it and try again.";
            }

            var now = DateTime.UtcNow;
            order.Status = OrderStatus.Cancelled;
            order.Payments.Single().Status = PaymentStatus.Cancelled;
            var delivery = order.Deliveries.Single();
            delivery.Status = DeliveryStatus.Cancelled;
            order.StatusHistory.Add(new OrderStatusHistory
            {
                FromStatus = OrderStatus.New,
                ToStatus = OrderStatus.Cancelled,
                ChangedByUserId = userId,
                ChangedAtUtc = now,
                Reason = reason
            });
            delivery.StatusHistory.Add(new DeliveryStatusHistory
            {
                FromStatus = DeliveryStatus.AwaitingCourier,
                ToStatus = DeliveryStatus.Cancelled,
                ChangedByUserId = userId,
                ChangedAtUtc = now,
                Reason = reason
            });

            // Existing rowversions on order, payment and delivery protect the atomic save from competing writers.
            try
            {
                await db.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateConcurrencyException)
            {
                return "The order has changed. Review it and try again.";
            }
            catch (DbUpdateException)
            {
                return "The cancellation could not be saved. Try again.";
            }
        }

        private static bool CanCancel(Order order)
        {
            if (order.Status != OrderStatus.New || order.Payments.Count != 1 || order.Deliveries.Count != 1)
            {
                return false;
            }
            var payment = order.Payments.Single();
            var delivery = order.Deliveries.Single();
            return payment.Status == PaymentStatus.Pending && payment.CollectedAtUtc == null
                && payment.CollectedByUserId == null && payment.Method == PaymentMethod.CashOnDelivery
                && delivery.Status == DeliveryStatus.AwaitingCourier && delivery.CourierId == null
                && delivery.AssignedAtUtc == null && delivery.PickedUpAtUtc == null && delivery.DeliveredAtUtc == null;
        }
    }
}
