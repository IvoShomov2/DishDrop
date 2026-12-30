using DishDrop.Core.DTOs.Orders;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DishDrop.Core.Services.Orders
{
    public class RestaurantOrderService : IRestaurantOrderService
    {
        private const string Conflict = "The order has changed. Review it and try again.";
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> users;

        public RestaurantOrderService(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            this.db = db;
            this.users = users;
        }

        public async Task<RestaurantOrderListDto?> GetOrdersAsync(string ownerId)
        {
            var owner = await GetEligibleOwnerAsync(ownerId);
            if (owner == null)
            {
                return null;
            }

            var restaurant = await db.Restaurants.AsNoTracking().SingleOrDefaultAsync(r =>
                r.OwnerId == ownerId && r.ApprovalStatus == ApprovalStatus.Approved);
            if (restaurant == null)
            {
                return null;
            }

            var query = db.Orders.AsNoTracking().Where(o => o.RestaurantId == restaurant.Id);
            if (owner.IsBlockPending)
            {
                query = query.Where(o => o.Status == OrderStatus.Accepted || o.Status == OrderStatus.Preparing);
            }

            var orders = await query.OrderByDescending(o => o.CreatedAtUtc).ThenByDescending(o => o.Id)
                .Select(o => new OrderSummaryDto
                {
                    Id = o.Id,
                    OrderNumber = o.OrderNumber,
                    RestaurantName = o.RestaurantNameSnapshot,
                    Status = o.Status,
                    CreatedAtUtc = o.CreatedAtUtc,
                    Total = o.TotalAmount,
                    Currency = o.CurrencyCode,
                    ItemCount = o.Items.Sum(i => i.Quantity),
                    PaymentStatus = o.Payments.Select(p => (PaymentStatus?)p.Status).SingleOrDefault()
                }).ToListAsync();

            return new RestaurantOrderListDto
            {
                RestaurantName = restaurant.Name,
                CompletionOnly = owner.IsBlockPending,
                IsSuspended = !restaurant.IsActive,
                Orders = orders
            };
        }

        public async Task<RestaurantOrderDetailsDto?> GetDetailsAsync(string ownerId, int id)
        {
            var owner = await GetEligibleOwnerAsync(ownerId);
            if (owner == null)
            {
                return null;
            }

            var order = await db.Orders.AsNoTracking().Include(o => o.Restaurant)
                .Include(o => o.Items).Include(o => o.StatusHistory)
                .Include(o => o.Payments).Include(o => o.Deliveries).AsSingleQuery()
                .SingleOrDefaultAsync(o => o.Id == id && o.Restaurant.OwnerId == ownerId
                    && o.Restaurant.ApprovalStatus == ApprovalStatus.Approved);
            if (order == null)
            {
                return null;
            }
            if (owner.IsBlockPending && order.Status != OrderStatus.Accepted && order.Status != OrderStatus.Preparing)
            {
                return null;
            }

            var details = new RestaurantOrderDetailsDto
            {
                Summary = new OrderSummaryDto
                {
                    Id = order.Id,
                    OrderNumber = order.OrderNumber,
                    RestaurantName = order.RestaurantNameSnapshot,
                    Status = order.Status,
                    CreatedAtUtc = order.CreatedAtUtc,
                    Total = order.TotalAmount,
                    Currency = order.CurrencyCode,
                    ItemCount = order.Items.Sum(i => i.Quantity),
                    PaymentStatus = order.Payments.SingleOrDefault()?.Status
                },
                Subtotal = order.Subtotal,
                DeliveryFee = order.DeliveryFee,
                Note = order.CustomerNote,
                RowVersion = Convert.ToBase64String(order.RowVersion),
                CompletionOnly = owner.IsBlockPending,
                CanReview = !owner.IsBlockPending && order.Restaurant.IsActive && CanReviewNewOrder(order),
                CanPrepare = order.Status == OrderStatus.Accepted,
                CanMarkReady = order.Status == OrderStatus.Preparing
            };

            foreach (var item in order.Items.OrderBy(i => i.Id))
            {
                details.Items.Add(new OrderLineDto
                {
                    DishName = item.DishName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    LineTotal = item.LineTotal
                });
            }
            foreach (var entry in order.StatusHistory.OrderBy(h => h.ChangedAtUtc).ThenBy(h => h.Id))
            {
                details.History.Add(new OrderHistoryDto
                {
                    Status = OrderSummaryDto.GetStatusText(entry.ToStatus),
                    ChangedAtUtc = entry.ChangedAtUtc,
                    Reason = entry.Reason
                });
            }

            return details;
        }

        public async Task<string?> AcceptAsync(string ownerId, int id, string rowVersion)
        {
            var owner = await GetEligibleOwnerAsync(ownerId);
            if (owner == null || owner.IsBlockPending)
            {
                return "Your account cannot accept new orders.";
            }

            var order = await FindOwnedOrderAsync(ownerId, id);
            if (order == null || !order.Restaurant.IsActive || !CanReviewNewOrder(order))
            {
                return "This order cannot be accepted.";
            }
            if (Convert.ToBase64String(order.RowVersion) != rowVersion)
            {
                return Conflict;
            }

            return await SaveStatusAsync(order, ownerId, OrderStatus.Accepted, "Order accepted.", DateTime.UtcNow);
        }

        public async Task<string?> RejectAsync(string ownerId, int id, string reason, string rowVersion)
        {
            var owner = await GetEligibleOwnerAsync(ownerId);
            if (owner == null || owner.IsBlockPending)
            {
                return "Your account cannot reject new orders.";
            }
            reason = reason?.Trim() ?? "";
            if (reason.Length < 3 || reason.Length > 500)
            {
                return "Enter a rejection reason between 3 and 500 characters.";
            }

            var order = await FindOwnedOrderAsync(ownerId, id);
            if (order == null || !order.Restaurant.IsActive || !CanReviewNewOrder(order))
            {
                return "This order cannot be rejected.";
            }
            if (Convert.ToBase64String(order.RowVersion) != rowVersion)
            {
                return Conflict;
            }

            var now = DateTime.UtcNow;
            order.Payments.Single().Status = PaymentStatus.Cancelled;
            var delivery = order.Deliveries.Single();
            delivery.Status = DeliveryStatus.Cancelled;
            delivery.StatusHistory.Add(new DeliveryStatusHistory
            {
                FromStatus = DeliveryStatus.AwaitingCourier,
                ToStatus = DeliveryStatus.Cancelled,
                ChangedByUserId = ownerId,
                ChangedAtUtc = now,
                Reason = reason
            });

            return await SaveStatusAsync(order, ownerId, OrderStatus.Rejected, reason, now);
        }

        public async Task<string?> StartPreparingAsync(string ownerId, int id, string rowVersion)
        {
            if (await GetEligibleOwnerAsync(ownerId) == null)
            {
                return "Your account cannot process orders.";
            }

            var order = await FindOwnedOrderAsync(ownerId, id);
            if (order == null || order.Status != OrderStatus.Accepted)
            {
                return "Only accepted orders can enter preparation.";
            }
            if (Convert.ToBase64String(order.RowVersion) != rowVersion)
            {
                return Conflict;
            }

            return await SaveStatusAsync(order, ownerId, OrderStatus.Preparing, "Preparation started.", DateTime.UtcNow);
        }

        public async Task<string?> MarkReadyAsync(string ownerId, int id, string rowVersion)
        {
            if (await GetEligibleOwnerAsync(ownerId) == null)
            {
                return "Your account cannot process orders.";
            }

            var order = await FindOwnedOrderAsync(ownerId, id);
            if (order == null || order.Status != OrderStatus.Preparing)
            {
                return "Only orders in preparation can be marked ready.";
            }
            if (Convert.ToBase64String(order.RowVersion) != rowVersion)
            {
                return Conflict;
            }

            return await SaveStatusAsync(order, ownerId, OrderStatus.Ready, "Order ready for pickup.", DateTime.UtcNow);
        }

        private async Task<ApplicationUser?> GetEligibleOwnerAsync(string ownerId)
        {
            var owner = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == ownerId);
            if (owner == null || !owner.IsActive)
            {
                return null;
            }

            var roles = await users.GetRolesAsync(owner);
            if (!roles.Contains(RoleNames.Customer) || !roles.Contains(RoleNames.Restaurant)
                || roles.Any(role => role != RoleNames.Customer && role != RoleNames.Restaurant))
            {
                return null;
            }
            if (await db.CourierProfiles.AnyAsync(profile => profile.UserId == ownerId))
            {
                return null;
            }

            return owner;
        }

        private async Task<Order?> FindOwnedOrderAsync(string ownerId, int id)
        {
            return await db.Orders.Include(o => o.Restaurant).Include(o => o.Payments).Include(o => o.Deliveries)
                .SingleOrDefaultAsync(o => o.Id == id && o.Restaurant.OwnerId == ownerId
                    && o.Restaurant.ApprovalStatus == ApprovalStatus.Approved);
        }

        private static bool CanReviewNewOrder(Order order)
        {
            if (order.Status != OrderStatus.New || order.Payments.Count != 1 || order.Deliveries.Count != 1)
            {
                return false;
            }

            var payment = order.Payments.Single();
            var delivery = order.Deliveries.Single();
            return payment.Status == PaymentStatus.Pending && payment.Method == PaymentMethod.CashOnDelivery
                && payment.CollectedAtUtc == null && payment.CollectedByUserId == null
                && delivery.Status == DeliveryStatus.AwaitingCourier && delivery.CourierId == null
                && delivery.AssignedAtUtc == null && delivery.PickedUpAtUtc == null && delivery.DeliveredAtUtc == null;
        }

        private async Task<string?> SaveStatusAsync(Order order, string ownerId, OrderStatus status, string reason, DateTime now)
        {
            order.StatusHistory.Add(new OrderStatusHistory
            {
                FromStatus = order.Status,
                ToStatus = status,
                ChangedByUserId = ownerId,
                ChangedAtUtc = now,
                Reason = reason
            });
            order.Status = status;

            // The order rowversion prevents competing acceptance and cancellation; one save also commits all histories.
            try
            {
                await db.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict;
            }
            catch (DbUpdateException)
            {
                return "The order change could not be saved. Try again.";
            }
        }
    }
}
