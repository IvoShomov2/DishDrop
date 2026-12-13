using DishDrop.Core.DTOs.Restaurants;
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
    public class RestaurantApplicationService : IRestaurantApplicationService
    {
        private const string Conflict = "Данните са променени. Презаредете страницата и проверете текущото състояние.";
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> users;

        public RestaurantApplicationService(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            this.db = db;
            this.users = users;
        }

        public async Task<IReadOnlyList<DeliveryDistrictDto>> DistrictsAsync()
        {
            var areas = await db.DeliveryAreas.AsNoTracking()
                .Where(area => area.IsActive)
                .OrderBy(area => area.Name)
                .ToListAsync();
            var districts = new List<DeliveryDistrictDto>();
            foreach (var area in areas)
            {
                districts.Add(new DeliveryDistrictDto
                {
                    Id = area.Id,
                    Name = area.Name
                });
            }
            return districts;
        }

        public async Task<bool> CanApplyAsync(string userId)
        {
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return false;
            }
            return await IsEligibleApplicantAsync(user);
        }

        public async Task<RestaurantApplicationDetailsDto?> OwnAsync(string userId)
        {
            if (!await CanApplyAsync(userId))
            {
                return null;
            }
            var restaurant = await db.Restaurants.AsNoTracking().Include(restaurant => restaurant.DeliveryArea)
                .Include(restaurant => restaurant.ApprovalHistory).SingleOrDefaultAsync(r => r.OwnerId == userId);
            if (restaurant == null)
            {
                return null;
            }
            return CreateApplicationDetailsDto(restaurant);
        }

        public async Task<RestaurantApplicationDetailsDto?> AdminDetailsAsync(string adminId, int id)
        {
            if (!await CanReviewAsync(adminId))
            {
                return null;
            }
            var restaurant = await db.Restaurants.AsNoTracking().Include(restaurant => restaurant.DeliveryArea)
                .Include(restaurant => restaurant.ApprovalHistory).SingleOrDefaultAsync(r => r.Id == id);
            if (restaurant == null)
            {
                return null;
            }
            return CreateApplicationDetailsDto(restaurant);
        }

        public async Task<IReadOnlyList<RestaurantApplicationDetailsDto>> ListAsync(string adminId)
        {
            if (!await CanReviewAsync(adminId))
            {
                return Array.Empty<RestaurantApplicationDetailsDto>();
            }
            var restaurants = await db.Restaurants.AsNoTracking()
                .Include(restaurant => restaurant.DeliveryArea)
                .Include(restaurant => restaurant.ApprovalHistory)
                .OrderBy(restaurant => restaurant.ApprovalStatus)
                .ThenBy(restaurant => restaurant.CreatedAtUtc)
                .ToListAsync();
            var applications = new List<RestaurantApplicationDetailsDto>();
            foreach (var restaurant in restaurants)
            {
                applications.Add(CreateApplicationDetailsDto(restaurant));
            }
            return applications;
        }

        public async Task<RestaurantOperationResultDto> SubmitApplicationAsync(string userId, RestaurantApplicationInputDto data)
        {
            data.Name = data.Name?.Trim() ?? "";
            data.Description = data.Description?.Trim() ?? "";
            data.Address = data.Address?.Trim() ?? "";
            data.PhoneNumber = data.PhoneNumber?.Trim() ?? "";
            if (!Validator.TryValidateObject(data, new ValidationContext(data), new List<ValidationResult>(), true)
                || data.DeliveryFee != decimal.Round(data.DeliveryFee ?? 0, 2))
            {
                return new RestaurantOperationResultDto(false, "Проверете задължителните полета, телефона и таксата (до два знака след десетичната запетая).");
            }
            try
            {
                // Keep account eligibility and this application change consistent during concurrent commands.
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var user = await LockApplicantAsync(userId);
                if (user == null || !await IsEligibleApplicantAsync(user) || await users.IsInRoleAsync(user, RoleNames.Restaurant))
                {
                    return new RestaurantOperationResultDto(false, "Акаунтът няма право да кандидатства за ресторант.");
                }
                if (!await db.DeliveryAreas.AnyAsync(a => a.Id == data.DeliveryAreaId && a.IsActive))
                {
                    return new RestaurantOperationResultDto(false, "Изберете активен район от списъка.");
                }
                var restaurant = await db.Restaurants.SingleOrDefaultAsync(r => r.OwnerId == userId);
                if (restaurant != null)
                {
                    return new RestaurantOperationResultDto(false, "Вече имате ресторант или кандидатура.");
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
                restaurant.Name = data.Name;
                restaurant.Description = data.Description;
                restaurant.Address = data.Address;
                restaurant.PhoneNumber = data.PhoneNumber;
                restaurant.DeliveryAreaId = data.DeliveryAreaId;
                restaurant.DeliveryFee = data.DeliveryFee!.Value;
                restaurant.ApprovalStatus = ApprovalStatus.Pending;
                restaurant.ApprovalHistory.Add(new RestaurantApprovalHistory
                {
                    FromStatus = null,
                    ToStatus = ApprovalStatus.Pending,
                    ChangedByUserId = userId,
                    ChangedAtUtc = DateTime.UtcNow,
                    Reason = "Подадена кандидатура"
                });
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new RestaurantOperationResultDto(true);
            }
            catch (Exception exception) when (IsConflict(exception))
            {
                db.ChangeTracker.Clear();
                return new RestaurantOperationResultDto(false, Conflict);
            }
        }

        public async Task<RestaurantOperationResultDto> ResubmitApplicationAsync(string userId, int id, string rowVersion, RestaurantApplicationInputDto data)
        {
            data.Name = data.Name?.Trim() ?? "";
            data.Description = data.Description?.Trim() ?? "";
            data.Address = data.Address?.Trim() ?? "";
            data.PhoneNumber = data.PhoneNumber?.Trim() ?? "";
            if (!Validator.TryValidateObject(data, new ValidationContext(data), new List<ValidationResult>(), true)
                || data.DeliveryFee != decimal.Round(data.DeliveryFee ?? 0, 2))
            {
                return new RestaurantOperationResultDto(false, "Проверете задължителните полета, телефона и таксата (до два знака след десетичната запетая).");
            }
            try
            {
                // Keep account eligibility and this application change consistent during concurrent commands.
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var user = await LockApplicantAsync(userId);
                if (user == null || !await IsEligibleApplicantAsync(user) || await users.IsInRoleAsync(user, RoleNames.Restaurant))
                {
                    return new RestaurantOperationResultDto(false, "Акаунтът няма право да кандидатства за ресторант.");
                }
                if (!await db.DeliveryAreas.AnyAsync(a => a.Id == data.DeliveryAreaId && a.IsActive))
                {
                    return new RestaurantOperationResultDto(false, "Изберете активен район от списъка.");
                }
                var restaurant = await db.Restaurants.SingleOrDefaultAsync(r => r.OwnerId == userId);
                if (restaurant == null || restaurant.Id != id || restaurant.ApprovalStatus != ApprovalStatus.Rejected
                    || !MatchesRowVersion(restaurant, rowVersion))
                {
                    return new RestaurantOperationResultDto(false, Conflict);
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
                    FromStatus = ApprovalStatus.Rejected,
                    ToStatus = ApprovalStatus.Pending,
                    ChangedByUserId = userId,
                    ChangedAtUtc = DateTime.UtcNow,
                    Reason = "Повторно подадена кандидатура"
                });
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new RestaurantOperationResultDto(true);
            }
            catch (Exception exception) when (IsConflict(exception))
            {
                db.ChangeTracker.Clear();
                return new RestaurantOperationResultDto(false, Conflict);
            }
        }

        public async Task<RestaurantOperationResultDto> ApproveApplicationAsync(string adminId, int id, string rowVersion, string? reason)
        {
            reason = reason?.Trim();
            // Both review decisions have a reason, as required by the approval convention.
            if (string.IsNullOrEmpty(reason) || reason.Length < 3 || reason.Length > 500)
            {
                return new RestaurantOperationResultDto(false, "Въведете причина от 3 до 500 знака.");
            }
            try
            {
                // Keep account eligibility and this application change consistent during concurrent commands.
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var ownerId = await db.Restaurants.Where(r => r.Id == id).Select(r => r.OwnerId).SingleOrDefaultAsync();
                if (ownerId == null)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                var owner = await LockApplicantAsync(ownerId);
                if (!await CanReviewAsync(adminId))
                {
                    return new RestaurantOperationResultDto(false, "Нямате право за административен преглед.");
                }
                var restaurant = await db.Restaurants.SingleAsync(r => r.Id == id);
                await db.Entry(restaurant).ReloadAsync();
                if (restaurant.ApprovalStatus != ApprovalStatus.Pending || !MatchesRowVersion(restaurant, rowVersion))
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                if (owner == null || !await IsEligibleApplicantAsync(owner))
                {
                    return new RestaurantOperationResultDto(false, "Кандидатът вече не отговаря на условията за одобрение.");
                }
                if (!await db.Roles.AnyAsync(r => r.NormalizedName == RoleNames.Restaurant.ToUpperInvariant()))
                {
                    return new RestaurantOperationResultDto(false, "Ролите трябва да бъдат предварително подготвени от администратора.");
                }
                var roleResult = await users.AddToRoleAsync(owner!, RoleNames.Restaurant);
                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return new RestaurantOperationResultDto(false, "Одобрението не е записано. Ролята не може да бъде присвоена.");
                }
                restaurant.ApprovalStatus = ApprovalStatus.Approved;
                restaurant.ApprovalHistory.Add(new RestaurantApprovalHistory
                {
                    FromStatus = ApprovalStatus.Pending,
                    ToStatus = ApprovalStatus.Approved,
                    ChangedByUserId = adminId,
                    ChangedAtUtc = DateTime.UtcNow,
                    Reason = reason
                });
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new RestaurantOperationResultDto(true);
            }
            catch (Exception exception) when (IsConflict(exception))
            {
                db.ChangeTracker.Clear();
                return new RestaurantOperationResultDto(false, Conflict);
            }
        }

        public async Task<RestaurantOperationResultDto> RejectApplicationAsync(string adminId, int id, string rowVersion, string? reason)
        {
            reason = reason?.Trim();
            // Both review decisions have a reason, as required by the approval convention.
            if (string.IsNullOrEmpty(reason) || reason.Length < 3 || reason.Length > 500)
            {
                return new RestaurantOperationResultDto(false, "Въведете причина от 3 до 500 знака.");
            }
            try
            {
                // Keep account eligibility and this application change consistent during concurrent commands.
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var ownerId = await db.Restaurants.Where(r => r.Id == id).Select(r => r.OwnerId).SingleOrDefaultAsync();
                if (ownerId == null)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                await LockApplicantAsync(ownerId);
                if (!await CanReviewAsync(adminId))
                {
                    return new RestaurantOperationResultDto(false, "Нямате право за административен преглед.");
                }
                var restaurant = await db.Restaurants.SingleAsync(r => r.Id == id);
                await db.Entry(restaurant).ReloadAsync();
                if (restaurant.ApprovalStatus != ApprovalStatus.Pending || !MatchesRowVersion(restaurant, rowVersion))
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                restaurant.ApprovalStatus = ApprovalStatus.Rejected;
                restaurant.ApprovalHistory.Add(new RestaurantApprovalHistory
                {
                    FromStatus = ApprovalStatus.Pending,
                    ToStatus = ApprovalStatus.Rejected,
                    ChangedByUserId = adminId,
                    ChangedAtUtc = DateTime.UtcNow,
                    Reason = reason
                });
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return new RestaurantOperationResultDto(true);
            }
            catch (Exception exception) when (IsConflict(exception))
            {
                db.ChangeTracker.Clear();
                return new RestaurantOperationResultDto(false, Conflict);
            }
        }

        private async Task<ApplicationUser?> LockApplicantAsync(string userId)
        {
            // Serialize commands for this applicant before checking roles/profile and ownership.
            // The surrounding Serializable transaction retains role/profile range locks; HOLDLOCK is redundant.
            var user = await db.Users.FromSqlInterpolated($"SELECT * FROM [AspNetUsers] WITH (UPDLOCK) WHERE [Id] = {userId}")
                .SingleOrDefaultAsync();
            if (user != null)
            {
                // A scoped caller may reuse this service after a previous command.
                await db.Entry(user).ReloadAsync();
            }
            return user;
        }

        private async Task<bool> IsEligibleApplicantAsync(ApplicationUser user)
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
            if (roles.Contains(RoleNames.Admin) || roles.Contains(RoleNames.Courier))
            {
                return false;
            }
            if (await db.CourierProfiles.AnyAsync(profile => profile.UserId == user.Id))
            {
                return false;
            }
            return true;
        }

        public async Task<bool> CanReviewAsync(string id)
        {
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id);
            if (user == null || !user.IsActive || user.IsBlockPending)
            {
                return false;
            }
            var roles = await users.GetRolesAsync(user);
            return roles.Count == 1 && roles.Contains(RoleNames.Admin);
        }

        private static RestaurantApplicationDetailsDto CreateApplicationDetailsDto(Restaurant restaurant)
        {
            var history = restaurant.ApprovalHistory
                .OrderByDescending(entry => entry.ChangedAtUtc)
                .ThenByDescending(entry => entry.Id)
                .ToList();
            var historyDetails = new List<RestaurantApplicationHistoryDto>();
            foreach (var entry in history)
            {
                historyDetails.Add(new RestaurantApplicationHistoryDto
                {
                    Status = entry.ToStatus,
                    AtUtc = entry.ChangedAtUtc,
                    Reason = entry.Reason
                });
            }
            string? rejectionReason = null;
            if (restaurant.ApprovalStatus == ApprovalStatus.Rejected && history.Count > 0)
            {
                rejectionReason = history[0].Reason;
            }
            return new RestaurantApplicationDetailsDto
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
                RejectionReason = rejectionReason,
                History = historyDetails
            };
        }

        private static bool MatchesRowVersion(Restaurant restaurant, string? version)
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
                if (error is not SqlException sql)
                {
                    continue;
                }

                if (sql.Number == 1205)
                {
                    return true;
                }

                var isDuplicateKey = sql.Number == 2601 || sql.Number == 2627;
                if (isDuplicateKey && sql.Message.Contains("IX_Restaurant_OwnerId"))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
