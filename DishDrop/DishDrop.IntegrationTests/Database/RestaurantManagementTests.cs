using DishDrop.Core.DTOs.Restaurants;
using System.Net;
using DishDrop.Core.Services.Restaurants;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class RestaurantManagementTests
    {
        [Fact]
        public async Task HttpOwnerEntryAndInformation_RejectForeignIdsAndOverpostingAndProtectAllMutations()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            using var client = await LoginAsync(factory, "owner");
            var html = await client.GetStringAsync("/MyRestaurant");
            Assert.Contains("My restaurant", html);
            Assert.Contains("/MyRestaurant/Information", html);
            Assert.DoesNotContain("restaurant-management.js", html);
            Assert.DoesNotMatch(@"<script\b[^>]*\bsrc=""[^""]*jquery\.validate", html);
            Assert.DoesNotContain("Information.RowVersion", html);
            Assert.DoesNotContain("Acceptance.RowVersion", html);
            var informationHtml = await client.GetStringAsync("/MyRestaurant/Information");
            Assert.Contains("Information.RowVersion", informationHtml);
            Assert.DoesNotContain("Acceptance.RowVersion", informationHtml);
            var scheduleHtml = await client.GetStringAsync("/MyRestaurant/Schedule");
            Assert.Contains("novalidate", scheduleHtml);
            Assert.DoesNotContain("Schedule.RowVersion", scheduleHtml);
            Assert.Contains("aria-controls=\"week-times-0\"", scheduleHtml);
            Assert.DoesNotContain("Information.RowVersion", scheduleHtml);
            var coverageHtml = await client.GetStringAsync("/MyRestaurant/Coverage");
            Assert.Contains("Coverage.RestaurantId", coverageHtml);
            Assert.DoesNotContain("Coverage.RowVersion", coverageHtml);
            Assert.DoesNotContain("Schedule.Days", coverageHtml);
            var acceptanceHtml = await client.GetStringAsync("/MyRestaurant/Acceptance");
            Assert.Contains("Acceptance.RowVersion", acceptanceHtml);
            Assert.DoesNotContain("Information.RowVersion", acceptanceHtml);
            Assert.DoesNotContain("Other synthetic restaurant", html);
            using (var foreign = await client.GetAsync("/MyRestaurant/Index/2"))
            {
                Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
            }
            foreach (var action in new[] { "Information", "Schedule", "Coverage", "Acceptance" })
            {
                using var get = await client.GetAsync("/MyRestaurant/" + action);
                // GET renders only its section; mutations still require a valid antiforgery token.
                Assert.Equal(HttpStatusCode.OK, get.StatusCode);
                using var csrf = await client.PostAsync("/MyRestaurant/" + action, new FormUrlEncodedContent(new Dictionary<string, string>()));
                Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            }
            var details = (await GetAsync(factory))!;
            var fields = Fields(details.RowVersion);
            fields["Information.RestaurantId"] = "2";
            fields["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(client, "/MyRestaurant");
            using (var foreign = await client.PostAsync("/MyRestaurant/Information", new FormUrlEncodedContent(fields)))
            {
                Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
            }
            fields["Information.RestaurantId"] = "1";
            fields["Information.OwnerId"] = "other";
            fields["Information.Slug"] = "forged";
            fields["Information.ApprovalStatus"] = "2";
            fields["Information.IsActive"] = "false";
            fields["Information.IsAcceptingOrders"] = "true";
            fields["Information.CreatedAtUtc"] = "2000-01-01";
            fields["Information.Name"] = "  Updated synthetic restaurant  ";
            DateTime created;
            await using (var db = database.Context()) { created = (await db.Restaurants.SingleAsync(r => r.Id == 1)).CreatedAtUtc; }
            using (var saved = await client.PostAsync("/MyRestaurant/Information", new FormUrlEncodedContent(fields)))
            {
                Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
            }
            await using var read = database.Context();
            var restaurant = await read.Restaurants.SingleAsync(r => r.Id == 1);
            Assert.Equal("Updated synthetic restaurant", restaurant.Name);
            Assert.Equal("owner", restaurant.OwnerId); Assert.Equal("synthetic-owner", restaurant.Slug);
            Assert.Equal(ApprovalStatus.Approved, restaurant.ApprovalStatus); Assert.True(restaurant.IsActive);
            Assert.False(restaurant.IsAcceptingOrders); Assert.Equal(created, restaurant.CreatedAtUtc);
            Assert.Equal("Approved synthetic history", (await read.RestaurantApprovalHistories.SingleAsync()).Reason);
            Assert.Equal("Other synthetic restaurant", (await read.Restaurants.SingleAsync(r => r.Id == 2)).Name);
            Assert.Null(await GetAsync(factory, "owner", 2));
            Assert.Empty(await read.RestaurantWorkingPeriods.ToListAsync());
            Assert.Empty(await read.RestaurantDeliveryAreas.ToListAsync());
        }

        [Fact]
        public async Task HttpAnonymousAndNonOwnerRoles_CannotEnterManagement()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            using var anonymous = IdentityRegistrationTests.Client(factory);
            using var unauthenticated = await anonymous.GetAsync("/MyRestaurant");
            Assert.Equal(HttpStatusCode.Redirect, unauthenticated.StatusCode);
            Assert.Contains("Login", unauthenticated.Headers.Location!.ToString());
            foreach (var id in new[] { "customer", "admin", "courier" })
            {
                using var client = await LoginAsync(factory, id);
                using var denied = await client.GetAsync("/MyRestaurant");
                Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
                Assert.Contains("AccessDenied", denied.Headers.Location!.ToString());
                foreach (var section in new[] { "Information", "Schedule", "Coverage", "Acceptance" })
                {
                    using var sectionDenied = await client.GetAsync("/MyRestaurant/" + section);
                    Assert.Equal(HttpStatusCode.Redirect, sectionDenied.StatusCode);
                    Assert.Contains("AccessDenied", sectionDenied.Headers.Location!.ToString());
                }
                Assert.Null(await GetAsync(factory, id));
            }
        }

        [Theory]
        [InlineData("InactiveAccount")]
        [InlineData("PendingBlock")]
        [InlineData("PendingApproval")]
        [InlineData("RejectedApproval")]
        [InlineData("Admin")]
        [InlineData("Courier")]
        [InlineData("CourierProfile")]
        [InlineData("MissingRole")]
        [InlineData("SuspendedRestaurant")]
        public async Task CurrentEligibility_IsCheckedForEverySection(string restriction)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var details = (await GetAsync(factory))!;
            using var client = await LoginAsync(factory, "owner");
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var user = (await users.FindByIdAsync("owner"))!;
                if (restriction == "Admin" || restriction == "Courier") { Assert.True((await users.AddToRoleAsync(user, restriction)).Succeeded); }
                if (restriction == "MissingRole") { Assert.True((await users.RemoveFromRoleAsync(user, RoleNames.Restaurant)).Succeeded); }
            }
            await using (var db = database.Context())
            {
                var user = await db.Users.SingleAsync(u => u.Id == "owner");
                var restaurant = await db.Restaurants.SingleAsync(r => r.Id == 1);
                if (restriction == "InactiveAccount") { user.IsActive = false; }
                if (restriction == "PendingBlock") { user.IsBlockPending = true; }
                if (restriction == "PendingApproval") { restaurant.ApprovalStatus = ApprovalStatus.Pending; }
                if (restriction == "RejectedApproval") { restaurant.ApprovalStatus = ApprovalStatus.Rejected; }
                if (restriction == "SuspendedRestaurant") { restaurant.IsActive = false; }
                if (restriction == "CourierProfile") { db.CourierProfiles.Add(new CourierProfile { UserId = "owner" }); }
                await db.SaveChangesAsync();
            }
            Assert.False((await CallAsync(factory, s => s.SaveInformationAsync("owner", 1, details.RowVersion, Information()))).Succeeded);
            Assert.False((await CallAsync(factory, s => s.SaveWeeklyScheduleAsync("owner", 1, Week()))).Succeeded);
            Assert.False((await CallAsync(factory, s => s.SaveDeliveryCoverageAsync("owner", 1, new[] { 1 }))).Succeeded);
            Assert.False((await CallAsync(factory, s => s.SaveAcceptancePreferenceAsync("owner", 1, details.RowVersion, true))).Succeeded);
            using var response = await client.GetAsync("/MyRestaurant");
            if (restriction == "SuspendedRestaurant")
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
                Assert.Contains("Professional activity suspended", html);
                foreach (var section in new[] { "Information", "Schedule", "Coverage", "Acceptance" })
                {
                    var sectionHtml = await client.GetStringAsync("/MyRestaurant/" + section);
                    Assert.Contains("disabled", sectionHtml);
                }
            }
            else { Assert.Equal(HttpStatusCode.Redirect, response.StatusCode); }
            await using var read = database.Context();
            Assert.False((await read.Restaurants.SingleAsync(r => r.Id == 1)).IsAcceptingOrders);
            Assert.Empty(await read.RestaurantWorkingPeriods.ToListAsync());
            Assert.Empty(await read.RestaurantDeliveryAreas.ToListAsync());
        }

        [Theory]
        [InlineData("Name")]
        [InlineData("Description")]
        [InlineData("Address")]
        [InlineData("Phone")]
        [InlineData("FeeNegative")]
        [InlineData("FeeHigh")]
        [InlineData("FeePrecision")]
        [InlineData("FeeMissing")]
        [InlineData("InactiveDistrict")]
        [InlineData("UnknownDistrict")]
        [InlineData("ImageScheme")]
        [InlineData("ImageLength")]
        public async Task Information_ServerRejectsInvalidFieldsWithoutChangingVersion(string invalid)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var details = (await GetAsync(factory))!;
            var data = Information();
            switch (invalid)
            {
                case "Name": data.Name = "A"; break;
                case "Description": data.Description = "short"; break;
                case "Address": data.Address = " "; break;
                case "Phone": data.PhoneNumber = "abc1234567"; break;
                case "FeeNegative": data.DeliveryFee = -.01m; break;
                case "FeeHigh": data.DeliveryFee = 100; break;
                case "FeePrecision": data.DeliveryFee = 1.001m; break;
                case "FeeMissing": data.DeliveryFee = null; break;
                case "InactiveDistrict": data.DeliveryAreaId = 3; break;
                case "UnknownDistrict": data.DeliveryAreaId = 99999; break;
                case "ImageScheme": data.ImageUrl = "javascript:alert(1)"; break;
                case "ImageLength": data.ImageUrl = "https://example.invalid/" + new string('a', 500); break;
            }
            Assert.False((await CallAsync(factory, s => s.SaveInformationAsync("owner", 1, details.RowVersion, data))).Succeeded);
            Assert.Equal(details.RowVersion, (await GetAsync(factory))!.RowVersion);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("99.99")]
        public async Task Information_AcceptsFeeBoundariesWithoutRequiringScheduleOrCoverage(string fee)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var details = (await GetAsync(factory))!;
            var data = Information(); data.DeliveryFee = decimal.Parse(fee, System.Globalization.CultureInfo.InvariantCulture);
            Assert.True((await CallAsync(factory, s => s.SaveInformationAsync("owner", 1, details.RowVersion, data))).Succeeded);
            var current = (await GetAsync(factory))!;
            Assert.Equal(data.DeliveryFee, current.DeliveryFee); Assert.NotEqual(details.RowVersion, current.RowVersion);
            Assert.True((await CallAsync(factory, s => s.SaveAcceptancePreferenceAsync("owner", 1, current.RowVersion, true))).Succeeded);
            await using var db = database.Context();
            Assert.True((await db.Restaurants.SingleAsync(r => r.Id == 1)).IsAcceptingOrders);
            Assert.Empty(await db.RestaurantWorkingPeriods.ToListAsync()); Assert.Empty(await db.RestaurantDeliveryAreas.ToListAsync());
        }

        [Fact]
        public async Task WeeklySchedule_RepresentsDaysOffAndRefusesInvalidOrDuplicateDays()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var details = (await GetAsync(factory))!;
            foreach (var invalid in new[] { "Duplicate", "Missing", "Unknown", "Overnight", "Equal", "MissingTime" })
            {
                var days = Week().ToList();
                if (invalid == "Duplicate") { days[1].Day = days[0].Day; }
                if (invalid == "Missing") { days.RemoveAt(0); }
                if (invalid == "Unknown") { days[0].Day = 7; }
                if (invalid == "Overnight") { days[1].OpensAt = new TimeOnly(23, 0); days[1].ClosesAt = new TimeOnly(1, 0); }
                if (invalid == "Equal") { days[1].ClosesAt = days[1].OpensAt; }
                if (invalid == "MissingTime") { days[1].ClosesAt = null; }
                Assert.False((await CallAsync(factory, s => s.SaveWeeklyScheduleAsync("owner", 1, days))).Succeeded);
            }
            Assert.True((await CallAsync(factory, s => s.SaveWeeklyScheduleAsync("owner", 1, Week()))).Succeeded);
            var saved = (await GetAsync(factory))!;
            Assert.Equal(details.RowVersion, saved.RowVersion);
            await using (var read = database.Context())
            {
                Assert.Equal(5, await read.RestaurantWorkingPeriods.CountAsync());
                Assert.False(await read.RestaurantWorkingPeriods.AnyAsync(p => p.DayOfWeek == DayOfWeek.Sunday || p.DayOfWeek == DayOfWeek.Saturday));
            }
            var allOff = Week(); foreach (var day in allOff) { day.DayOff = true; }
            Assert.True((await CallAsync(factory, s => s.SaveWeeklyScheduleAsync("owner", 1, allOff))).Succeeded);
            await using var db = database.Context(); Assert.Empty(await db.RestaurantWorkingPeriods.ToListAsync());
        }

        [Fact]
        public async Task Coverage_RequiresActiveSelectionAndSoftDeactivatesWithoutDeletingLinks()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var details = (await GetAsync(factory))!;
            foreach (var ids in new[] { Array.Empty<int>(), new[] { 3 }, new[] { 999 }, new[] { 1, 1 } })
            {
                Assert.False((await CallAsync(factory, s => s.SaveDeliveryCoverageAsync("owner", 1, ids))).Succeeded);
            }
            Assert.True((await CallAsync(factory, s => s.SaveDeliveryCoverageAsync("owner", 1, new[] { 1 }))).Succeeded);
            var first = (await GetAsync(factory))!;
            Assert.True((await CallAsync(factory, s => s.SaveDeliveryCoverageAsync("owner", 1, new[] { 2 }))).Succeeded);
            var second = (await GetAsync(factory))!;
            await using (var db = database.Context())
            {
                var links = await db.RestaurantDeliveryAreas.OrderBy(a => a.DeliveryAreaId).ToArrayAsync();
                Assert.Equal(2, links.Length); Assert.False(links[0].IsActive); Assert.True(links[1].IsActive);
                Assert.Equal(1, (await db.Restaurants.SingleAsync(r => r.Id == 1)).DeliveryAreaId);
            }
            Assert.True((await CallAsync(factory, s => s.SaveDeliveryCoverageAsync("owner", 1, new[] { 1, 2 }))).Succeeded);
            await using var read = database.Context(); Assert.Equal(2, await read.RestaurantDeliveryAreas.CountAsync());
            Assert.All(await read.RestaurantDeliveryAreas.ToListAsync(), a => Assert.True(a.IsActive));
        }

        [Fact]
        public async Task IndependentSections_SaveWithoutCrossSectionVersionSynchronization()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var before = (await GetAsync(factory))!;
            var commands = await Task.WhenAll(
                CallAsync(factory, s => s.SaveWeeklyScheduleAsync("owner", 1, Week())),
                CallAsync(factory, s => s.SaveDeliveryCoverageAsync("owner", 1, new[] { 1 })));
            Assert.All(commands, result => Assert.True(result.Succeeded));
            Assert.Equal(before.RowVersion, (await GetAsync(factory))!.RowVersion);
            Assert.True((await CallAsync(factory, s => s.SaveInformationAsync("owner", 1, before.RowVersion, Information()))).Succeeded);
            var current = (await GetAsync(factory))!;
            Assert.True((await CallAsync(factory, s => s.SaveAcceptancePreferenceAsync("owner", 1, current.RowVersion, true))).Succeeded);
            await using var read = database.Context();
            Assert.Equal("Updated synthetic restaurant", (await read.Restaurants.SingleAsync(r => r.Id == 1)).Name);
            Assert.True((await read.Restaurants.SingleAsync(r => r.Id == 1)).IsAcceptingOrders);
            Assert.True(await read.RestaurantWorkingPeriods.AnyAsync());
            Assert.True(await read.RestaurantDeliveryAreas.AnyAsync());
        }

        [Theory]
        [InlineData("RestaurantWorkingPeriod")]
        [InlineData("RestaurantDeliveryArea")]
        public async Task FailedChildSave_RollsBackAllChangesAndAggregateVersion(string table)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var details = (await GetAsync(factory))!;
            // Failure injection is confined to this disposable database; no product migration/schema change.
            await using (var db = database.Context())
            {
                var failureSql = table == "RestaurantWorkingPeriod"
                    ? "CREATE TRIGGER [SyntheticWriteFailure] ON [RestaurantWorkingPeriod] AFTER INSERT AS THROW 51099, 'Synthetic atomicity failure', 1;"
                    : "CREATE TRIGGER [SyntheticWriteFailure] ON [RestaurantDeliveryArea] AFTER INSERT AS THROW 51099, 'Synthetic atomicity failure', 1;";
                await db.Database.ExecuteSqlRawAsync(failureSql);
            }
            await using var mutationScope = factory.Services.CreateAsyncScope();
            var service = mutationScope.ServiceProvider.GetRequiredService<IRestaurantManagementService>();
            var result = table == "RestaurantWorkingPeriod"
                ? await service.SaveWeeklyScheduleAsync("owner", 1, Week())
                : await service.SaveDeliveryCoverageAsync("owner", 1, new[] { 1, 2 });
            Assert.False(result.Succeeded);
            var sameScope = (await service.GetOwnedRestaurantAsync("owner"))!;
            Assert.All(sameScope.Week, day => Assert.True(day.DayOff));
            Assert.DoesNotContain(sameScope.Districts, district => district.IsSelected);
            Assert.Equal(details.RowVersion, sameScope.RowVersion);
            Assert.DoesNotContain("51099", result.Error!); Assert.DoesNotContain("SQL", result.Error!);
            Assert.Equal(details.RowVersion, (await GetAsync(factory))!.RowVersion);
            await using var read = database.Context();
            Assert.Empty(await read.RestaurantWorkingPeriods.ToListAsync()); Assert.Empty(await read.RestaurantDeliveryAreas.ToListAsync());
            Assert.Single(await read.RestaurantApprovalHistories.ToListAsync());
        }

        [Theory]
        [InlineData("Information.DeliveryFee", "not-a-decimal")]
        [InlineData("Information.DeliveryAreaId", "not-an-id")]
        public async Task MalformedInformationInput_PreservesBindingErrorAndDoesNotSaveDefaults(string field, string malformed)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            using var client = await LoginAsync(factory, "owner");
            var before = (await GetAsync(factory))!;
            var fields = Fields(before.RowVersion);
            fields[field] = malformed;
            fields["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(client, "/MyRestaurant");

            using var response = await client.PostAsync("/MyRestaurant/Information", new FormUrlEncodedContent(fields));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            Assert.Contains(malformed, html);
            var after = (await GetAsync(factory))!;
            Assert.Equal(before.RowVersion, after.RowVersion);
            Assert.Equal(before.DeliveryFee, after.DeliveryFee);
            Assert.Equal(before.DeliveryAreaId, after.DeliveryAreaId);
            Assert.Equal(before.Name, after.Name);
        }

        [Theory]
        [InlineData("10:15", "22:45", true)]
        [InlineData("10:00", "10:00", false)]
        [InlineData("23:00", "10:00", false)]
        [InlineData("not-a-time", "22:00", false)]
        [InlineData("10:00", "not-a-time", false)]
        [InlineData("", "22:00", false)]
        [InlineData("10:00:30", "22:00", false)]
        public async Task WeeklySchedule_HttpPreservesTimeValidationAndBindingErrors(string opensAt, string closesAt, bool valid)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            using var client = await LoginAsync(factory, "owner");
            var before = (await GetAsync(factory))!;
            var fields = new Dictionary<string, string>
            {
                ["Schedule.RestaurantId"] = "1",
                ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(client, "/MyRestaurant")
            };
            for (var day = 0; day < 7; day++)
            {
                var prefix = $"Schedule.Days[{day}]";
                fields[prefix + ".Day"] = day.ToString();
                fields[prefix + ".DayOff"] = (day == 0 || day == 6).ToString();
                if (day > 0 && day < 6)
                {
                    fields[prefix + ".OpensAt"] = "10:00";
                    fields[prefix + ".ClosesAt"] = "22:00";
                }
            }
            fields["Schedule.Days[1].OpensAt"] = opensAt;
            fields["Schedule.Days[1].ClosesAt"] = closesAt;

            using var response = await client.PostAsync("/MyRestaurant/Schedule", new FormUrlEncodedContent(fields));
            var after = (await GetAsync(factory))!;
            await using var db = database.Context();
            if (valid)
            {
                Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
                Assert.Equal(before.RowVersion, after.RowVersion);
                Assert.Equal(5, await db.RestaurantWorkingPeriods.CountAsync(period => period.RestaurantId == 1));
                var monday = await db.RestaurantWorkingPeriods.SingleAsync(period => period.RestaurantId == 1 && period.DayOfWeek == DayOfWeek.Monday);
                Assert.Equal(new TimeOnly(10, 15), monday.OpensAt);
                Assert.Equal(new TimeOnly(22, 45), monday.ClosesAt);
                Assert.False(await db.RestaurantWorkingPeriods.AnyAsync(period => period.RestaurantId == 1
                    && (period.DayOfWeek == DayOfWeek.Sunday || period.DayOfWeek == DayOfWeek.Saturday)));
            }
            else
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Equal(before.RowVersion, after.RowVersion);
                Assert.Empty(await db.RestaurantWorkingPeriods.Where(period => period.RestaurantId == 1).ToListAsync());
                var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
                Assert.Contains("validation-summary-errors", html);
                if (opensAt == "not-a-time" || closesAt == "not-a-time")
                {
                    Assert.Contains("not-a-time", html);
                }
            }
        }

        [Fact]
        public async Task WeeklySchedule_DayOffIgnoresMalformedHiddenTimesWithoutDiscardingWorkingDayInput()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            using var client = await LoginAsync(factory, "owner");
            var before = (await GetAsync(factory))!;
            var fields = new Dictionary<string, string>
            {
                ["Schedule.RestaurantId"] = "1",
                ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(client, "/MyRestaurant")
            };
            for (var day = 0; day < 7; day++)
            {
                var prefix = $"Schedule.Days[{day}]";
                fields[prefix + ".Day"] = day.ToString();
                fields[prefix + ".DayOff"] = (day != 2).ToString();
                fields[prefix + ".OpensAt"] = "malformed-hidden-time";
                fields[prefix + ".ClosesAt"] = "23:59:30";
            }
            fields["Schedule.Days[2].OpensAt"] = "10:15";
            fields["Schedule.Days[2].ClosesAt"] = "22:45";
            using var response = await client.PostAsync("/MyRestaurant/Schedule", new FormUrlEncodedContent(fields));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(before.RowVersion, (await GetAsync(factory))!.RowVersion);
            await using var db = database.Context();
            var period = Assert.Single(await db.RestaurantWorkingPeriods.Where(period => period.RestaurantId == 1).ToListAsync());
            Assert.Equal(DayOfWeek.Tuesday, period.DayOfWeek);
            Assert.Equal(new TimeOnly(10, 15), period.OpensAt);
            Assert.Equal(new TimeOnly(22, 45), period.ClosesAt);
        }

        [Fact]
        public async Task Information_AcceptsNormalizedMaximumLengthsAndOptionalImage()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var before = (await GetAsync(factory))!;
            var information = Information();
            information.Name = "  " + new string('А', DataConstants.Restaurant.NameMaxLength) + "  ";
            information.Description = new string('Б', DataConstants.Restaurant.DescriptionMaxLength);
            information.Address = new string('В', DataConstants.Restaurant.AddressMaxLength);
            information.PhoneNumber = "+123456789012345";
            information.ImageUrl = "   ";

            var result = await CallAsync(factory, service =>
                service.SaveInformationAsync("owner", 1, before.RowVersion, information));

            Assert.True(result.Succeeded);
            var saved = (await GetAsync(factory))!;
            Assert.Equal(new string('А', DataConstants.Restaurant.NameMaxLength), saved.Name);
            Assert.Equal(information.Description, saved.Description);
            Assert.Equal(information.Address, saved.Address);
            Assert.Equal(information.PhoneNumber, saved.PhoneNumber);
            Assert.Null(saved.ImageUrl);
            Assert.NotEqual(before.RowVersion, saved.RowVersion);
        }

        [Fact]
        public async Task WeeklySchedule_RejectsMalformedDaysAndAcceptsAReorderedWeek()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var before = (await GetAsync(factory))!;

            var nullDay = Week();
            nullDay[6] = null!;
            var negativeDay = Week();
            negativeDay[6].Day = -1;
            var duplicateDay = Week();
            duplicateDay[6].Day = duplicateDay[0].Day;
            foreach (var invalid in new[] { nullDay, negativeDay, duplicateDay })
            {
                var rejected = await CallAsync(factory, service =>
                    service.SaveWeeklyScheduleAsync("owner", 1, invalid));
                Assert.False(rejected.Succeeded);
                Assert.Equal(before.RowVersion, (await GetAsync(factory))!.RowVersion);
            }

            var reordered = Week();
            reordered.Reverse();
            var result = await CallAsync(factory, service =>
                service.SaveWeeklyScheduleAsync("owner", 1, reordered));

            Assert.True(result.Succeeded);
            await using var read = database.Context();
            var periods = await read.RestaurantWorkingPeriods.OrderBy(period => period.DayOfWeek).ToListAsync();
            Assert.Equal(5, periods.Count);
            Assert.Equal(new[] { 1, 2, 3, 4, 5 }, periods.Select(period => (int)period.DayOfWeek));
        }

        private static RestaurantInformationDto Information()
        {
            return new RestaurantInformationDto { Name = "Updated synthetic restaurant", Description = "Synthetic description for an approved restaurant", Address = "Synthetic street 12", PhoneNumber = "+359 88-123-4567", DeliveryAreaId = 1, DeliveryFee = 2.50m };
        }

        private static List<RestaurantWorkingDayDto> Week()
        {
            return Enumerable.Range(0, 7).Select(day => new RestaurantWorkingDayDto { Day = day, DayOff = day == 0 || day == 6, OpensAt = day == 0 || day == 6 ? null : new TimeOnly(10, 0), ClosesAt = day == 0 || day == 6 ? null : new TimeOnly(22, 0) }).ToList();
        }


        [Fact]
        public async Task InvalidRestaurantVersions_AreRejectedIncludingNoOpAcceptance()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var before = (await GetAsync(factory))!;
            foreach (var version in new[] { null, "", " ", "%%%", "AA==", "AAAAAAAAAA==", "AAAAAAAAAAAA" })
            {
                Assert.False((await CallAsync(factory, service => service.SaveInformationAsync("owner", 1, version!, Information()))).Succeeded);
                Assert.False((await CallAsync(factory, service => service.SaveAcceptancePreferenceAsync("owner", 1, version!, before.IsAcceptingOrders))).Succeeded);
            }
            var current = (await GetAsync(factory))!;
            Assert.Equal(before.RowVersion, current.RowVersion);
            Assert.Equal(before.Name, current.Name);
            Assert.Equal(before.IsAcceptingOrders, current.IsAcceptingOrders);
        }

        private static Dictionary<string, string> Fields(string version)
        {
            return new Dictionary<string, string> { ["Information.RestaurantId"] = "1", ["Information.RowVersion"] = version, ["Information.Name"] = "Updated synthetic restaurant", ["Information.Description"] = "Synthetic restaurant description", ["Information.Address"] = "Synthetic street 12", ["Information.PhoneNumber"] = "+359 88-123-4567", ["Information.DeliveryAreaId"] = "1", ["Information.DeliveryFee"] = "2.50" };
        }

        private static async Task SetupAsync(SqlTestDatabase database, WebApplicationFactory<DishDrop.Web.Program> factory)
        {
            await IdentityRegistrationTests.ProvisionRolesAsync(database);
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                foreach (var id in new[] { "owner", "other", "customer", "admin", "courier" })
                {
                    var user = new ApplicationUser { Id = id, Email = id + "@example.invalid", UserName = id + "@example.invalid", FirstName = "Synthetic", LastName = "Account" };
                    Assert.True((await users.CreateAsync(user, "Abcdefg1")).Succeeded);
                    var roles = id == "admin" ? new[] { RoleNames.Admin } : id == "courier" ? new[] { RoleNames.Customer, RoleNames.Courier }
                        : id == "owner" || id == "other" ? new[] { RoleNames.Customer, RoleNames.Restaurant } : new[] { RoleNames.Customer };
                    Assert.True((await users.AddToRolesAsync(user, roles)).Succeeded);
                }
            }
            await using var db = database.Context();
            db.DeliveryAreas.AddRange(new DeliveryArea { Name = "Synthetic district one", NormalizedName = "SYNTHETIC ONE" }, new DeliveryArea { Name = "Synthetic district two", NormalizedName = "SYNTHETIC TWO" }, new DeliveryArea { Name = "Synthetic inactive district", NormalizedName = "SYNTHETIC INACTIVE", IsActive = false });
            await db.SaveChangesAsync();
            foreach (var id in new[] { "owner", "other" })
            {
                db.Restaurants.Add(new Restaurant { OwnerId = id, Name = id == "owner" ? "Synthetic restaurant" : "Other synthetic restaurant", Description = "Synthetic restaurant description", Slug = "synthetic-" + id, Address = "Synthetic street 12", PhoneNumber = "+359881234567", DeliveryAreaId = 1, DeliveryFee = 2.50m, ApprovalStatus = ApprovalStatus.Approved });
            }
            await db.SaveChangesAsync();
            db.RestaurantApprovalHistories.Add(new RestaurantApprovalHistory { RestaurantId = 1, FromStatus = ApprovalStatus.Pending, ToStatus = ApprovalStatus.Approved, ChangedByUserId = "admin", ChangedAtUtc = DateTime.UtcNow, Reason = "Approved synthetic history" });
            await db.SaveChangesAsync();
        }

        private static async Task<HttpClient> LoginAsync(WebApplicationFactory<DishDrop.Web.Program> factory, string id)
        {
            var client = IdentityRegistrationTests.Client(factory);
            using var response = await IdentityRegistrationTests.PostAsync(client, "/Identity/Account/Login", new Dictionary<string, string> { ["Input.Email"] = id + "@example.invalid", ["Input.Password"] = "Abcdefg1" });
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            return client;
        }

        private static async Task<RestaurantManagementDetailsDto?> GetAsync(WebApplicationFactory<DishDrop.Web.Program> factory, string owner = "owner", int? id = null)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IRestaurantManagementService>().GetOwnedRestaurantAsync(owner, id);
        }

        private static async Task<RestaurantOperationResultDto> CallAsync(WebApplicationFactory<DishDrop.Web.Program> factory, Func<IRestaurantManagementService, Task<RestaurantOperationResultDto>> command)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            return await command(scope.ServiceProvider.GetRequiredService<IRestaurantManagementService>());
        }
    }
}
