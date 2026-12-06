using System.ComponentModel.DataAnnotations;
using System.Data;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DishDrop.Core.Services.Restaurants
{
    public sealed class RestaurantApplicationService : IRestaurantApplicationService
    {
        private const string Conflict = "Данните са променени. Презаредете страницата и проверете текущото състояние.";
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> users;

        public RestaurantApplicationService(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            this.db = db;
            this.users = users;
        }

        public async Task<IReadOnlyList<DistrictChoice>> DistrictsAsync()
        {
            return await db.DeliveryAreas.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.Name)
                .Select(a => new DistrictChoice { Id = a.Id, Name = a.Name }).ToListAsync();
        }

        public async Task<bool> CanApplyAsync(string userId)
        {
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId);
            return user != null && await EligibleAsync(user);
        }

        public Task<bool> CanReviewAsync(string userId)
        {
            return IsAdminAsync(userId);
        }

        public async Task<ApplicationDetails?> OwnAsync(string userId)
        {
            if (!await CanApplyAsync(userId))
            {
                return null;
            }
            var restaurant = await Query().SingleOrDefaultAsync(r => r.OwnerId == userId);
            return restaurant == null ? null : Details(restaurant);
        }

        public async Task<ApplicationDetails?> AdminDetailsAsync(string adminId, int id)
        {
            if (!await IsAdminAsync(adminId))
            {
                return null;
            }
            var restaurant = await Query().SingleOrDefaultAsync(r => r.Id == id);
            return restaurant == null ? null : Details(restaurant);
        }

        public async Task<IReadOnlyList<ApplicationDetails>> ListAsync(string adminId)
        {
            if (!await IsAdminAsync(adminId))
            {
                return Array.Empty<ApplicationDetails>();
            }
            var restaurants = await Query().OrderBy(r => r.ApprovalStatus).ThenBy(r => r.CreatedAtUtc).ToListAsync();
            return restaurants.Select(Details).ToArray();
        }

        public async Task<ApplicationResult> SubmitAsync(string userId, RestaurantApplicationData data, int? id = null, string? rowVersion = null)
        {
            data.Name = data.Name?.Trim() ?? "";
            data.Description = data.Description?.Trim() ?? "";
            data.Address = data.Address?.Trim() ?? "";
            data.PhoneNumber = data.PhoneNumber?.Trim() ?? "";
            if (!Validator.TryValidateObject(data, new ValidationContext(data), new List<ValidationResult>(), true)
                || data.DeliveryFee != decimal.Round(data.DeliveryFee ?? 0, 2))
            {
                return new ApplicationResult(false, "Проверете задължителните полета, телефона и таксата (до два знака след десетичната запетая).");
            }
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var user = await LockApplicantAsync(userId);
                if (user == null || !await EligibleAsync(user) || await users.IsInRoleAsync(user, RoleNames.Restaurant))
                {
                    return new ApplicationResult(false, "Акаунтът няма право да кандидатства за ресторант.");
                }
                if (!await db.DeliveryAreas.AnyAsync(a => a.Id == data.DeliveryAreaId && a.IsActive))
                {
                    return new ApplicationResult(false, "Изберете активен район от списъка.");
                }
                var restaurant = await db.Restaurants.SingleOrDefaultAsync(r => r.OwnerId == userId);
                ApprovalStatus? fromStatus = null;
                if (id.HasValue)
                {
                    if (restaurant == null || restaurant.Id != id || restaurant.ApprovalStatus != ApprovalStatus.Rejected
                        || !Matches(restaurant, rowVersion))
                    {
                        return new ApplicationResult(false, Conflict);
                    }
                    fromStatus = restaurant.ApprovalStatus;
                }
                else
                {
                    if (restaurant != null)
                    {
                        return new ApplicationResult(false, "Вече имате ресторант или кандидатура.");
                    }
                    restaurant = new Restaurant
                    {
                        OwnerId = userId,
                        Slug = "restaurant-" + Guid.NewGuid().ToString("D"),
                        IsActive = true,
                        IsAcceptingOrders = false,
                        CreatedAtUtc = DateTime.UtcNow
                    };
                    db.Restaurants.Add(restaurant);
                }
                restaurant.Name = data.Name;
                restaurant.Description = data.Description;
                restaurant.Address = data.Address;
                restaurant.PhoneNumber = data.PhoneNumber;
                restaurant.DeliveryAreaId = data.DeliveryAreaId;
                restaurant.DeliveryFee = data.DeliveryFee!.Value;
                restaurant.ApprovalStatus = ApprovalStatus.Pending;
                restaurant.ApprovalHistory.Add(new RestaurantApprovalHistory
                {
                    FromStatus = fromStatus,
                    ToStatus = ApprovalStatus.Pending,
                    ChangedByUserId = userId,
                    ChangedAtUtc = DateTime.UtcNow,
                    Reason = fromStatus == null ? "Подадена кандидатура" : "Повторно подадена кандидатура"
                });
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new ApplicationResult(true);
            }
            catch (Exception exception) when (IsConflict(exception))
            {
                db.ChangeTracker.Clear();
                return new ApplicationResult(false, Conflict);
            }
        }

        public async Task<ApplicationResult> ReviewAsync(string adminId, int id, string rowVersion, bool approve, string? reason)
        {
            reason = reason?.Trim();
            // Both review decisions have a reason, as required by the approval convention.
            if (string.IsNullOrEmpty(reason) || reason.Length < 3 || reason.Length > 500)
            {
                return new ApplicationResult(false, "Въведете причина от 3 до 500 знака.");
            }
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var ownerId = await db.Restaurants.Where(r => r.Id == id).Select(r => r.OwnerId).SingleOrDefaultAsync();
                if (ownerId == null)
                {
                    return new ApplicationResult(false, Conflict);
                }
                var owner = await LockApplicantAsync(ownerId);
                if (!await IsAdminAsync(adminId))
                {
                    return new ApplicationResult(false, "Нямате право за административен преглед.");
                }
                var restaurant = await db.Restaurants.SingleAsync(r => r.Id == id);
                await db.Entry(restaurant).ReloadAsync();
                if (restaurant.ApprovalStatus != ApprovalStatus.Pending || !Matches(restaurant, rowVersion))
                {
                    return new ApplicationResult(false, Conflict);
                }
                if (approve && (owner == null || !await EligibleAsync(owner)))
                {
                    return new ApplicationResult(false, "Кандидатът вече не отговаря на условията за одобрение.");
                }
                if (approve && !await db.Roles.AnyAsync(r => r.NormalizedName == RoleNames.Restaurant.ToUpperInvariant()))
                {
                    return new ApplicationResult(false, "Ролите трябва да бъдат предварително подготвени от администратора.");
                }
                if (approve)
                {
                    var roleResult = await users.AddToRoleAsync(owner!, RoleNames.Restaurant);
                    if (!roleResult.Succeeded)
                    {
                        await transaction.RollbackAsync();
                        db.ChangeTracker.Clear();
                        return new ApplicationResult(false, "Одобрението не е записано. Ролята не може да бъде присвоена.");
                    }
                }
                var target = approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
                restaurant.ApprovalStatus = target;
                restaurant.ApprovalHistory.Add(new RestaurantApprovalHistory
                {
                    FromStatus = ApprovalStatus.Pending,
                    ToStatus = target,
                    ChangedByUserId = adminId,
                    ChangedAtUtc = DateTime.UtcNow,
                    Reason = reason
                });
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new ApplicationResult(true);
            }
            catch (Exception exception) when (IsConflict(exception))
            {
                db.ChangeTracker.Clear();
                return new ApplicationResult(false, Conflict);
            }
        }

        private async Task<ApplicationUser?> LockApplicantAsync(string userId)
        {
            // Serialize commands for this applicant before checking roles/profile and ownership.
            // Serializable role/profile reads retain key/range locks until the transaction ends.
            var user = await db.Users.FromSqlInterpolated($"SELECT * FROM [AspNetUsers] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {userId}")
                .SingleOrDefaultAsync();
            if (user != null)
            {
                // A scoped caller may reuse this service after a previous command.
                await db.Entry(user).ReloadAsync();
            }
            return user;
        }

        private async Task<bool> EligibleAsync(ApplicationUser user)
        {
            return user.IsActive && !user.IsBlockPending
                && await users.IsInRoleAsync(user, RoleNames.Customer)
                && !await users.IsInRoleAsync(user, RoleNames.Admin)
                && !await users.IsInRoleAsync(user, RoleNames.Courier)
                && !await db.CourierProfiles.AnyAsync(c => c.UserId == user.Id);
        }

        private async Task<bool> IsAdminAsync(string id)
        {
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id);
            if (user == null || !user.IsActive || user.IsBlockPending)
            {
                return false;
            }
            var roles = await users.GetRolesAsync(user);
            return roles.Count == 1 && roles.Contains(RoleNames.Admin);
        }

        private IQueryable<Restaurant> Query()
        {
            return db.Restaurants.AsNoTracking().Include(r => r.DeliveryArea).Include(r => r.ApprovalHistory);
        }

        private static ApplicationDetails Details(Restaurant restaurant)
        {
            var history = restaurant.ApprovalHistory.OrderByDescending(h => h.ChangedAtUtc).ThenByDescending(h => h.Id).ToArray();
            return new ApplicationDetails
            {
                Id = restaurant.Id,
                Name = restaurant.Name,
                Description = restaurant.Description,
                Address = restaurant.Address,
                PhoneNumber = restaurant.PhoneNumber,
                DeliveryAreaId = restaurant.DeliveryAreaId,
                DeliveryFee = restaurant.DeliveryFee,
                District = restaurant.DeliveryArea.Name,
                Status = restaurant.ApprovalStatus,
                RowVersion = Convert.ToBase64String(restaurant.RowVersion),
                RejectionReason = restaurant.ApprovalStatus == ApprovalStatus.Rejected ? history.FirstOrDefault()?.Reason : null,
                History = history.Select(h => new ApplicationHistory { Status = h.ToStatus, AtUtc = h.ChangedAtUtc, Reason = h.Reason }).ToArray()
            };
        }

        private static bool Matches(Restaurant restaurant, string? version)
        {
            return version != null && Convert.ToBase64String(restaurant.RowVersion) == version;
        }

        private static bool IsConflict(Exception exception)
        {
            if (exception is DbUpdateConcurrencyException)
            {
                return true;
            }
            for (Exception? error = exception; error != null; error = error.InnerException)
            {
                if (error is SqlException sql && (sql.Number == 1205
                    || ((sql.Number == 2601 || sql.Number == 2627) && sql.Message.Contains("IX_Restaurant_OwnerId"))))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
