using DishDrop.Core.DTOs.Restaurants;
using System.ComponentModel.DataAnnotations;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.AspNetCore.Identity;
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
            return await db.DeliveryAreas.AsNoTracking()
                .Where(area => area.IsActive)
                .OrderBy(area => area.Name)
                .Select(area => new DeliveryDistrictDto
                {
                    Id = area.Id,
                    Name = area.Name
                })
                .ToListAsync();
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
            if (!IsValidApplication(data))
            {
                return new RestaurantOperationResultDto(false, "Проверете задължителните полета, телефона и таксата (до два знака след десетичната запетая).");
            }
            try
            {
                // Validate current eligibility before applying the application change.

                var user = await db.Users.SingleOrDefaultAsync(user => user.Id == userId);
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

        public async Task<RestaurantOperationResultDto> ResubmitApplicationAsync(string userId, int id, string rowVersion, RestaurantApplicationInputDto data)
        {
            data.Name = data.Name?.Trim() ?? "";
            data.Description = data.Description?.Trim() ?? "";
            data.Address = data.Address?.Trim() ?? "";
            data.PhoneNumber = data.PhoneNumber?.Trim() ?? "";
            if (!IsValidApplication(data))
            {
                return new RestaurantOperationResultDto(false, "Проверете задължителните полета, телефона и таксата (до два знака след десетичната запетая).");
            }
            try
            {
                // Validate current eligibility before applying the application change.

                var user = await db.Users.SingleOrDefaultAsync(user => user.Id == userId);
                if (user == null || !await IsEligibleApplicantAsync(user) || await users.IsInRoleAsync(user, RoleNames.Restaurant))
                {
                    return new RestaurantOperationResultDto(false, "Акаунтът няма право да кандидатства за ресторант.");
                }
                if (!await db.DeliveryAreas.AnyAsync(a => a.Id == data.DeliveryAreaId && a.IsActive))
                {
                    return new RestaurantOperationResultDto(false, "Изберете активен район от списъка.");
                }
                var restaurant = await db.Restaurants.SingleOrDefaultAsync(r => r.OwnerId == userId);
                if (restaurant == null || restaurant.Id != id)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }

                if (restaurant.ApprovalStatus != ApprovalStatus.Rejected)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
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
                db.Entry(restaurant).Property(item => item.RowVersion).OriginalValue = submittedVersion;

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
                // Validate current eligibility before applying the application change.
                await using var transaction = await db.Database.BeginTransactionAsync();
                if (!await CanReviewAsync(adminId))
                {
                    return new RestaurantOperationResultDto(false, "Нямате право за административен преглед.");
                }
                var restaurant = await db.Restaurants.SingleOrDefaultAsync(restaurant => restaurant.Id == id);
                if (restaurant == null)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }
                var owner = await db.Users.SingleOrDefaultAsync(user => user.Id == restaurant.OwnerId);

                if (restaurant.ApprovalStatus != ApprovalStatus.Pending)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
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
                db.Entry(restaurant).Property(item => item.RowVersion).OriginalValue = submittedVersion;
                if (owner == null || !await IsEligibleApplicantAsync(owner))
                {
                    return new RestaurantOperationResultDto(false, "Кандидатът вече не отговаря на условията за одобрение.");
                }
                if (!await db.Roles.AnyAsync(r => r.NormalizedName == RoleNames.Restaurant.ToUpperInvariant()))
                {
                    return new RestaurantOperationResultDto(false, "Ролите трябва да бъдат предварително подготвени от администратора.");
                }
                var roleResult = await users.AddToRoleAsync(owner, RoleNames.Restaurant);
                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();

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
                // Validate current eligibility before applying the application change.

                if (!await CanReviewAsync(adminId))
                {
                    return new RestaurantOperationResultDto(false, "Нямате право за административен преглед.");
                }
                var restaurant = await db.Restaurants.SingleOrDefaultAsync(restaurant => restaurant.Id == id);
                if (restaurant == null)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
                }

                if (restaurant.ApprovalStatus != ApprovalStatus.Pending)
                {
                    return new RestaurantOperationResultDto(false, Conflict);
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
                db.Entry(restaurant).Property(item => item.RowVersion).OriginalValue = submittedVersion;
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

        // Both submission methods normalize text before checking these input rules.
        private static bool IsValidApplication(RestaurantApplicationInputDto data)
        {
            if (data.Name.Length < 2 || data.Name.Length > DataConstants.Restaurant.NameMaxLength)
            {
                return false;
            }

            if (data.Description.Length < 10 || data.Description.Length > DataConstants.Restaurant.DescriptionMaxLength)
            {
                return false;
            }

            if (data.Address.Length == 0 || data.Address.Length > DataConstants.Restaurant.AddressMaxLength)
            {
                return false;
            }

            if (data.PhoneNumber.Length == 0 || data.PhoneNumber.Length > DataConstants.Restaurant.PhoneNumberMaxLength)
            {
                return false;
            }

            var phoneRule = new RegularExpressionAttribute(@"^\+?(?:[ -]*[0-9]){7,15}[ -]*$");
            if (!phoneRule.IsValid(data.PhoneNumber))
            {
                return false;
            }

            if (data.DeliveryAreaId < 1)
            {
                return false;
            }

            if (!data.DeliveryFee.HasValue)
            {
                return false;
            }

            var fee = data.DeliveryFee.Value;
            if (fee < 0 || fee > 99.99m)
            {
                return false;
            }

            return fee == decimal.Round(fee, 2);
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

    }
}
