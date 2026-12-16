using DishDrop.Core.DTOs.Restaurants;
using System.ComponentModel.DataAnnotations;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DishDrop.Core.Services.Restaurants
{
    public class RestaurantManagementService : IRestaurantManagementService
    {
        private const string Conflict = "Данните са променени. Презаредете страницата и проверете текущото състояние.";
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> users;

        public RestaurantManagementService(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            this.db = db;
            this.users = users;
        }

        public async Task<RestaurantManagementDetailsDto?> GetOwnedRestaurantAsync(string ownerId, int? restaurantId = null)
        {
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == ownerId);
            if (user == null || !await IsEligibleOwnerAsync(user))
            {
                return null;
            }

            var restaurant = await db.Restaurants.AsNoTracking()
                .Include(restaurant => restaurant.DeliveryArea)
                .Include(restaurant => restaurant.WorkingPeriods)
                .Include(restaurant => restaurant.RestaurantDeliveryAreas)
                .SingleOrDefaultAsync(restaurant => restaurant.OwnerId == ownerId && restaurant.ApprovalStatus == ApprovalStatus.Approved);
            if (restaurant == null)
            {
                return null;
            }

            if (restaurantId.HasValue && restaurant.Id != restaurantId)
            {
                return null;
            }

            var week = new List<RestaurantWorkingDayDto>();
            for (var day = 0; day < 7; day++)
            {
                var period = restaurant.WorkingPeriods.SingleOrDefault(period => (int)period.DayOfWeek == day);
                week.Add(new RestaurantWorkingDayDto
                {
                    Day = day,
                    DayOff = period == null,
                    OpensAt = period?.OpensAt,
                    ClosesAt = period?.ClosesAt
                });
            }

            var areas = await db.DeliveryAreas.AsNoTracking().OrderBy(area => area.Name).ToListAsync();
            var districts = new List<RestaurantCoverageDistrictDto>();
            foreach (var area in areas)
            {
                districts.Add(new RestaurantCoverageDistrictDto
                {
                    Id = area.Id,
                    Name = area.Name,
                    IsActive = area.IsActive,
                    IsSelected = restaurant.RestaurantDeliveryAreas.Any(link => link.DeliveryAreaId == area.Id && link.IsActive)
                });
            }

            string? displayImageUrl = null;
            if (IsValidImageUrl(restaurant.ImagePath))
            {
                displayImageUrl = restaurant.ImagePath;
            }

            return new RestaurantManagementDetailsDto
            {
                Id = restaurant.Id,
                RowVersion = Convert.ToBase64String(restaurant.RowVersion),
                Name = restaurant.Name,
                Description = restaurant.Description,
                Address = restaurant.Address,
                PhoneNumber = restaurant.PhoneNumber,
                DeliveryAreaId = restaurant.DeliveryAreaId,
                District = restaurant.DeliveryArea.Name,
                DeliveryFee = restaurant.DeliveryFee,
                ImageUrl = restaurant.ImagePath,
                DisplayImageUrl = displayImageUrl,
                IsAdministrativelyActive = restaurant.IsActive,
                IsAcceptingOrders = restaurant.IsAcceptingOrders,
                Week = week,
                Districts = districts
            };
        }

        public async Task<RestaurantOperationResultDto> SaveInformationAsync(string ownerId, int restaurantId, string rowVersion, RestaurantInformationDto data)
        {
            data.Name = data.Name?.Trim() ?? "";
            data.Description = data.Description?.Trim() ?? "";
            data.Address = data.Address?.Trim() ?? "";
            data.PhoneNumber = data.PhoneNumber?.Trim() ?? "";
            data.ImageUrl = string.IsNullOrWhiteSpace(data.ImageUrl) ? null : data.ImageUrl.Trim();

            const string validationError = "Проверете полетата, телефона, адреса на снимката и таксата с до два десетични знака.";
            if (data.Name.Length < 2 || data.Name.Length > DataConstants.Restaurant.NameMaxLength)
            {
                return new RestaurantOperationResultDto(false, validationError);
            }

            if (data.Description.Length < 10 || data.Description.Length > DataConstants.Restaurant.DescriptionMaxLength)
            {
                return new RestaurantOperationResultDto(false, validationError);
            }

            if (data.Address.Length == 0 || data.Address.Length > DataConstants.Restaurant.AddressMaxLength)
            {
                return new RestaurantOperationResultDto(false, validationError);
            }

            if (data.PhoneNumber.Length == 0 || data.PhoneNumber.Length > DataConstants.Restaurant.PhoneNumberMaxLength)
            {
                return new RestaurantOperationResultDto(false, validationError);
            }

            var phoneRule = new RegularExpressionAttribute(@"^\+?(?:[ -]*[0-9]){7,15}[ -]*$");
            if (!phoneRule.IsValid(data.PhoneNumber))
            {
                return new RestaurantOperationResultDto(false, validationError);
            }

            if (data.DeliveryAreaId < 1 || !data.DeliveryFee.HasValue)
            {
                return new RestaurantOperationResultDto(false, validationError);
            }

            var fee = data.DeliveryFee.Value;
            if (fee < 0 || fee > 99.99m || fee != decimal.Round(fee, 2))
            {
                return new RestaurantOperationResultDto(false, validationError);
            }

            if (data.ImageUrl?.Length > DataConstants.Restaurant.ImagePathMaxLength || !IsValidImageUrl(data.ImageUrl))
            {
                return new RestaurantOperationResultDto(false, validationError);
            }

            try
            {
                var user = await db.Users.SingleOrDefaultAsync(user => user.Id == ownerId);
                if (user == null || !await IsEligibleOwnerAsync(user))
                {
                    return new RestaurantOperationResultDto(false, "Акаунтът няма право да управлява ресторант в момента.");
                }

                var restaurant = await db.Restaurants.SingleOrDefaultAsync(restaurant => restaurant.OwnerId == ownerId);
                if (restaurant == null || restaurant.Id != restaurantId)
                {
                    return new RestaurantOperationResultDto(false, "Ресторантът не е достъпен за този акаунт.");
                }

                if (restaurant.ApprovalStatus != ApprovalStatus.Approved || !restaurant.IsActive)
                {
                    return new RestaurantOperationResultDto(false, "Редакциите са ограничени: ресторантът трябва да е одобрен и административно активен.");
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

                if (!await db.DeliveryAreas.AnyAsync(area => area.Id == data.DeliveryAreaId && area.IsActive))
                {
                    return new RestaurantOperationResultDto(false, "Изберете активен физически район от списъка.");
                }

                restaurant.Name = data.Name;
                restaurant.Description = data.Description;
                restaurant.Address = data.Address;
                restaurant.PhoneNumber = data.PhoneNumber;
                restaurant.DeliveryAreaId = data.DeliveryAreaId;
                restaurant.ImagePath = data.ImageUrl;
                restaurant.DeliveryFee = data.DeliveryFee!.Value;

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

        public async Task<RestaurantOperationResultDto> SaveWeeklyScheduleAsync(string ownerId, int restaurantId, IReadOnlyList<RestaurantWorkingDayDto> days)
        {
            const string scheduleError = "Въведете седем различни дни с един интервал в рамките на деня или отбележете почивен ден. Отварянето трябва да е преди затварянето.";
            if (days == null || days.Count != 7)
            {
                return new RestaurantOperationResultDto(false, scheduleError);
            }

            var submittedDays = new List<int>();
            foreach (var day in days)
            {
                if (day == null)
                {
                    return new RestaurantOperationResultDto(false, scheduleError);
                }

                if (day.Day < 0 || day.Day > 6)
                {
                    return new RestaurantOperationResultDto(false, scheduleError);
                }

                if (submittedDays.Contains(day.Day))
                {
                    return new RestaurantOperationResultDto(false, scheduleError);
                }

                submittedDays.Add(day.Day);

                if (!day.DayOff)
                {
                    if (!day.OpensAt.HasValue || !day.ClosesAt.HasValue || day.OpensAt >= day.ClosesAt)
                    {
                        return new RestaurantOperationResultDto(false, scheduleError);
                    }
                }
            }

            try
            {
                var user = await db.Users.SingleOrDefaultAsync(user => user.Id == ownerId);
                if (user == null || !await IsEligibleOwnerAsync(user))
                {
                    return new RestaurantOperationResultDto(false, "Акаунтът няма право да управлява ресторант в момента.");
                }

                var restaurant = await db.Restaurants.SingleOrDefaultAsync(restaurant => restaurant.OwnerId == ownerId);
                if (restaurant == null || restaurant.Id != restaurantId)
                {
                    return new RestaurantOperationResultDto(false, "Ресторантът не е достъпен за този акаунт.");
                }

                if (restaurant.ApprovalStatus != ApprovalStatus.Approved || !restaurant.IsActive)
                {
                    return new RestaurantOperationResultDto(false, "Редакциите са ограничени: ресторантът трябва да е одобрен и административно активен.");
                }

                var periods = await db.RestaurantWorkingPeriods.Where(period => period.RestaurantId == restaurant.Id).ToListAsync();
                foreach (var day in days)
                {
                    var period = periods.SingleOrDefault(period => (int)period.DayOfWeek == day.Day);
                    if (day.DayOff)
                    {
                        if (period != null)
                        {
                            db.RestaurantWorkingPeriods.Remove(period);
                        }
                    }
                    else if (period == null)
                    {
                        db.RestaurantWorkingPeriods.Add(new RestaurantWorkingPeriod
                        {
                            RestaurantId = restaurant.Id,
                            DayOfWeek = (DayOfWeek)day.Day,
                            OpensAt = day.OpensAt!.Value,
                            ClosesAt = day.ClosesAt!.Value
                        });
                    }
                    else
                    {
                        period.OpensAt = day.OpensAt!.Value;
                        period.ClosesAt = day.ClosesAt!.Value;
                    }
                }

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

        public async Task<RestaurantOperationResultDto> SaveDeliveryCoverageAsync(string ownerId, int restaurantId, IReadOnlyList<int> districts)
        {
            if (districts == null || districts.Count == 0 || districts.Distinct().Count() != districts.Count)
            {
                return new RestaurantOperationResultDto(false, "Изберете поне един активен район за доставка без повторения.");
            }

            try
            {
                var user = await db.Users.SingleOrDefaultAsync(user => user.Id == ownerId);
                if (user == null || !await IsEligibleOwnerAsync(user))
                {
                    return new RestaurantOperationResultDto(false, "Акаунтът няма право да управлява ресторант в момента.");
                }

                var restaurant = await db.Restaurants.SingleOrDefaultAsync(restaurant => restaurant.OwnerId == ownerId);
                if (restaurant == null || restaurant.Id != restaurantId)
                {
                    return new RestaurantOperationResultDto(false, "Ресторантът не е достъпен за този акаунт.");
                }

                if (restaurant.ApprovalStatus != ApprovalStatus.Approved || !restaurant.IsActive)
                {
                    return new RestaurantOperationResultDto(false, "Редакциите са ограничени: ресторантът трябва да е одобрен и административно активен.");
                }

                var activeDistrictCount = await db.DeliveryAreas.CountAsync(area => districts.Contains(area.Id) && area.IsActive);
                if (activeDistrictCount != districts.Count)
                {
                    return new RestaurantOperationResultDto(false, "Изберете само активни райони от списъка.");
                }

                var links = await db.RestaurantDeliveryAreas.Where(link => link.RestaurantId == restaurant.Id).ToListAsync();
                foreach (var link in links)
                {
                    link.IsActive = districts.Contains(link.DeliveryAreaId);
                }

                foreach (var districtId in districts)
                {
                    if (!links.Any(link => link.DeliveryAreaId == districtId))
                    {
                        db.RestaurantDeliveryAreas.Add(new RestaurantDeliveryArea
                        {
                            RestaurantId = restaurant.Id,
                            DeliveryAreaId = districtId,
                            IsActive = true
                        });
                    }
                }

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

        public async Task<RestaurantOperationResultDto> SaveAcceptancePreferenceAsync(string ownerId, int restaurantId, string rowVersion, bool accepting)
        {
            try
            {
                var user = await db.Users.SingleOrDefaultAsync(user => user.Id == ownerId);
                if (user == null || !await IsEligibleOwnerAsync(user))
                {
                    return new RestaurantOperationResultDto(false, "Акаунтът няма право да управлява ресторант в момента.");
                }

                var restaurant = await db.Restaurants.SingleOrDefaultAsync(restaurant => restaurant.OwnerId == ownerId);
                if (restaurant == null || restaurant.Id != restaurantId)
                {
                    return new RestaurantOperationResultDto(false, "Ресторантът не е достъпен за този акаунт.");
                }

                if (restaurant.ApprovalStatus != ApprovalStatus.Approved || !restaurant.IsActive)
                {
                    return new RestaurantOperationResultDto(false, "Редакциите са ограничени: ресторантът трябва да е одобрен и административно активен.");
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

                // This preference does not override schedule, coverage or checkout restrictions.
                restaurant.IsAcceptingOrders = accepting;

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

        private async Task<bool> IsEligibleOwnerAsync(ApplicationUser user)
        {
            var roles = await users.GetRolesAsync(user);
            if (!user.IsActive || user.IsBlockPending)
            {
                return false;
            }

            if (!roles.Contains(RoleNames.Restaurant) || !roles.Contains(RoleNames.Customer))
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

        private static bool IsValidImageUrl(string? value)
        {
            if (value == null)
            {
                return true;
            }

            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
            {
                return false;
            }

            return uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp;
        }

    }
}
