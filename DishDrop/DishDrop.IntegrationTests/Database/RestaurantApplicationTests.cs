using DishDrop.Core.DTOs.Restaurants;
using System.Net;
using System.Text.RegularExpressions;
using DishDrop.Core.Services.Restaurants;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using DishDrop.Data.Seeding;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class RestaurantApplicationTests
    {
        [Fact]
        public async Task HttpApplication_IsPendingIgnoresPrivilegesAndChecksAntiforgeryAndOwnership()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            using var customer = await LoginAsync(factory, "customer");
            var fields = Fields();
            fields["OwnerId"] = "admin";
            fields["Form.OwnerId"] = "admin";
            fields["Form.Slug"] = "forged";
            fields["Form.ApprovalStatus"] = "1";
            fields["Form.IsActive"] = "false";
            fields["Form.Role"] = "Admin";
            using (var csrf = await customer.PostAsync("/RestaurantApplications/Create", new FormUrlEncodedContent(fields)))
            {
                Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            }
            fields["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(customer, "/RestaurantApplications");
            using (var response = await customer.PostAsync("/RestaurantApplications/Create", new FormUrlEncodedContent(fields)))
            {
                Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            }
            await using var db = database.Context();
            var restaurant = await db.Restaurants.SingleAsync();
            Assert.Equal("customer", restaurant.OwnerId);
            Assert.Equal(ApprovalStatus.Pending, restaurant.ApprovalStatus);
            Assert.True(restaurant.IsActive);
            Assert.False(restaurant.IsAcceptingOrders);
            Assert.StartsWith("restaurant-", restaurant.Slug);
            Assert.True(Guid.TryParse(restaurant.Slug[11..], out _));
            Assert.Equal(2.5m, restaurant.DeliveryFee);
            Assert.Single(await db.RestaurantApprovalHistories.ToListAsync());
            Assert.False(await db.UserRoles.Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
                .AnyAsync(r => r.UserId == "customer" && r.Name != RoleNames.Customer));
            using var other = await LoginAsync(factory, "other");
            var html = await other.GetStringAsync("/RestaurantApplications");
            Assert.DoesNotContain("Synthetic restaurant", html);
            Assert.DoesNotContain("restaurant-applications.js", html);
            Assert.DoesNotMatch(@"<script\b[^>]*\bsrc=""[^""]*jquery\.validate", html);
            var foreignFields = Fields();
            foreignFields["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(other, "/RestaurantApplications");
            using var foreign = await other.PostAsync($"/RestaurantApplications/Resubmit/{restaurant.Id}", new FormUrlEncodedContent(foreignFields));
            Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
            using var denied = await customer.GetAsync("/Admin/RestaurantApplications");
            Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
            Assert.Contains("AccessDenied", denied.Headers.Location!.ToString());
            using var anonymous = IdentityRegistrationTests.Client(factory);
            using var loginRequired = await anonymous.GetAsync("/RestaurantApplications");
            Assert.Equal(HttpStatusCode.Redirect, loginRequired.StatusCode);
            using var admin = await LoginAsync(factory, "admin");
            var adminHtml = await admin.GetStringAsync("/Admin/RestaurantApplications");
            Assert.Contains("Synthetic restaurant", adminHtml);
            Assert.DoesNotContain("restaurant-applications.js", adminHtml);
            Assert.DoesNotMatch(@"<script\b[^>]*\bsrc=""[^""]*jquery\.validate", adminHtml);
            Assert.DoesNotContain("/RestaurantApplications/Create", adminHtml);
        }

        [Theory]
        [InlineData("Name", "A")]
        [InlineData("Description", "short")]
        [InlineData("Address", " ")]
        [InlineData("PhoneNumber", "123")]
        [InlineData("PhoneNumber", "letters1234567")]
        [InlineData("PhoneNumber", "1234567890123456")]
        [InlineData("DeliveryFee", "-0.01")]
        [InlineData("DeliveryFee", "100")]
        [InlineData("DeliveryFee", "1.001")]
        [InlineData("DeliveryFee", "")]
        [InlineData("DeliveryAreaId", "9999")]
        [InlineData("DeliveryAreaId", "2")]
        public async Task HttpInvalidInput_LeavesNoApplication(string field, string value)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            using var client = await LoginAsync(factory, "customer");
            var fields = Fields(); fields["Form." + field] = value;
            fields["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(client, "/RestaurantApplications");
            using var response = await client.PostAsync("/RestaurantApplications/Create", new FormUrlEncodedContent(fields));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            await using var db = database.Context(); Assert.Empty(await db.Restaurants.ToListAsync());
            Assert.Empty(await db.RestaurantApprovalHistories.ToListAsync());
        }

        [Theory]
        [InlineData("Inactive")]
        [InlineData("PendingBlock")]
        [InlineData("Courier")]
        [InlineData("ProfilePending")]
        [InlineData("ProfileRejected")]
        [InlineData("ProfileApproved")]
        [InlineData("Admin")]
        [InlineData("NoCustomer")]
        public async Task Eligibility_IsRecheckedAtSubmissionAndApproval(string conflict)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            Assert.True((await SubmitAsync(factory)).Succeeded);
            await SetConflictAsync(database, factory, conflict);
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>();
                Assert.False((await service.SubmitApplicationAsync("customer", Data())).Succeeded);
                var details = (await service.AdminDetailsAsync("admin", 1))!;
                Assert.False((await service.ApproveApplicationAsync("admin", 1, details.RowVersion, "Valid approval")).Succeeded);
            }
            await using var db = database.Context();
            Assert.Equal(ApprovalStatus.Pending, (await db.Restaurants.SingleAsync()).ApprovalStatus);
            Assert.Single(await db.RestaurantApprovalHistories.ToListAsync());
            var restaurantRole = await db.Roles.SingleAsync(r => r.Name == RoleNames.Restaurant);
            Assert.False(await db.UserRoles.AnyAsync(r => r.UserId == "customer" && r.RoleId == restaurantRole.Id));
        }

        [Fact]
        public async Task RejectCorrectResubmitApprove_UsesSameRecordSlugHistoryAndRejectsStaleCommands()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            Assert.True((await SubmitAsync(factory)).Succeeded);
            string originalSlug;
            await using (var db = database.Context()) { originalSlug = (await db.Restaurants.SingleAsync()).Slug; }
            using var admin = await LoginAsync(factory, "admin");
            var detailsPath = "/Admin/RestaurantApplications/Details/1";
            var html = await admin.GetStringAsync(detailsPath);
            var version = Version(html);
            using (var csrf = await admin.PostAsync("/Admin/RestaurantApplications/Reject/1", new FormUrlEncodedContent(new Dictionary<string, string>())))
            {
                Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            }
            foreach (var reason in new[] { "", "ab", new string('x', 501) })
            {
                using var invalid = await ReviewHttpAsync(admin, "Reject", version, reason);
                Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
            }
            using (var rejection = await ReviewHttpAsync(admin, "Reject", version, "Correct your fee"))
            {
                Assert.Equal(HttpStatusCode.Redirect, rejection.StatusCode);
            }
            using var customer = await LoginAsync(factory, "customer");
            Assert.Contains("Correct your fee", await customer.GetStringAsync("/RestaurantApplications"));
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>();
            var rejected = (await service.OwnAsync("customer"))!;
            Assert.False((await service.ResubmitApplicationAsync("customer", rejected.Id, version, Data())).Succeeded);
            var fields = Fields(); fields["Form.DeliveryFee"] = "0";
            fields["rowVersion"] = rejected.RowVersion;
            fields["Form.Slug"] = "changed";
            fields["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(customer, "/RestaurantApplications");
            using (var resubmitted = await customer.PostAsync("/RestaurantApplications/Resubmit/1", new FormUrlEncodedContent(fields)))
            {
                Assert.Equal(HttpStatusCode.Redirect, resubmitted.StatusCode);
            }
            var pending = (await service.AdminDetailsAsync("admin", 1))!;
            using (var approved = await ReviewHttpAsync(admin, "Approve", pending.RowVersion, "Meets the requirements"))
            {
                Assert.Equal(HttpStatusCode.Redirect, approved.StatusCode);
            }
            Assert.False((await service.RejectApplicationAsync("admin", 1, pending.RowVersion, "Stale rejection")).Succeeded);
            await using var db2 = database.Context();
            var restaurant = await db2.Restaurants.SingleAsync();
            Assert.Equal(originalSlug, restaurant.Slug); Assert.Equal(0m, restaurant.DeliveryFee);
            Assert.Equal(ApprovalStatus.Approved, restaurant.ApprovalStatus);
            var history = await db2.RestaurantApprovalHistories.OrderBy(h => h.Id).ToArrayAsync();
            Assert.Equal(4, history.Length);
            Assert.Equal(new[] { "customer", "admin", "customer", "admin" }, history.Select(h => h.ChangedByUserId));
            Assert.All(history, h => Assert.InRange(h.ChangedAtUtc, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow));
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var owner = (await users.FindByIdAsync("customer"))!;
            Assert.Equal(new[] { RoleNames.Customer, RoleNames.Restaurant }, (await users.GetRolesAsync(owner)).OrderBy(r => r));
            Assert.False(owner.EmailConfirmed);
        }

        [Fact]
        public async Task ConcurrentSubmissionsAndReviews_CommitExactlyOneCommand()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var submissions = await Task.WhenAll(SubmitAsync(factory), SubmitAsync(factory));
            Assert.Single(submissions, r => r.Succeeded);
            string version;
            await using (var db = database.Context()) { version = Convert.ToBase64String((await db.Restaurants.SingleAsync()).RowVersion); }
            async Task<RestaurantOperationResultDto> Review(bool approve)
            {
                await using var scope = factory.Services.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>();
                if (approve)
                {
                    return await service.ApproveApplicationAsync("admin", 1, version, "Concurrent review");
                }
                return await service.RejectApplicationAsync("admin", 1, version, "Concurrent review");
            }
            var reviews = await Task.WhenAll(Review(true), Review(false));
            Assert.Single(reviews, r => r.Succeeded);
            await using var read = database.Context();
            Assert.Single(await read.Restaurants.ToListAsync());
            Assert.Equal(2, await read.RestaurantApprovalHistories.CountAsync());
            var roleId = (await read.Roles.SingleAsync(r => r.Name == RoleNames.Restaurant)).Id;
            var hasRole = await read.UserRoles.AnyAsync(r => r.UserId == "customer" && r.RoleId == roleId);
            Assert.Equal((await read.Restaurants.SingleAsync()).ApprovalStatus == ApprovalStatus.Approved, hasRole);
        }

        [Fact]
        public async Task RoleAssignmentFailure_RollsBackApprovalHistoryAndAnyMembershipWrite()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            Assert.True((await SubmitAsync(factory)).Succeeded);
            await using var failing = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddScoped<UserManager<ApplicationUser>, WriteThenFailRoleManager>()));
            string version;
            await using (var db = database.Context()) { version = Convert.ToBase64String((await db.Restaurants.SingleAsync()).RowVersion); }
            await using var scope = failing.Services.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>()
                .ApproveApplicationAsync("admin", 1, version, "Valid approval");
            Assert.False(result.Succeeded);
            var current = (await scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>()
                .AdminDetailsAsync("admin", 1))!;
            Assert.Equal(ApprovalStatus.Pending, current.Status);
            Assert.Single(current.History);
            Assert.Equal(version, current.RowVersion);
            await using var read = database.Context();
            Assert.Equal(ApprovalStatus.Pending, (await read.Restaurants.SingleAsync()).ApprovalStatus);
            Assert.Equal(version, Convert.ToBase64String((await read.Restaurants.SingleAsync()).RowVersion));
            Assert.Single(await read.RestaurantApprovalHistories.ToListAsync());
            var roleId = (await read.Roles.SingleAsync(r => r.Name == RoleNames.Restaurant)).Id;
            Assert.False(await read.UserRoles.AnyAsync(r => r.UserId == "customer" && r.RoleId == roleId));
        }

        [Fact]
        public async Task DemoCourierWriter_RefusesToPromoteAnExistingCustomerApplicant()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            // Reserved demo ID/email are synthetic here; the existing-account seed path must not add Courier.
            await AddUserAsync(factory, "dishdrop-demo-courier", new[] { RoleNames.Customer }, "courier@example.com");
            Assert.True((await SubmitAsync(factory, "dishdrop-demo-courier")).Succeeded);
            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await using var scope = factory.Services.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync(true, "SyntheticDemo123");
            });
            await using var db = database.Context();
            Assert.False(await db.CourierProfiles.AnyAsync());
            Assert.Single(await db.Restaurants.ToListAsync());
            var roleId = (await db.Roles.SingleAsync(r => r.Name == RoleNames.Courier)).Id;
            Assert.False(await db.UserRoles.AnyAsync(r => r.UserId == "dishdrop-demo-courier" && r.RoleId == roleId));
        }

        [Theory]
        [InlineData("0")]
        [InlineData("99.99")]
        public async Task Service_ValidatesWithoutMvcAndAcceptsApprovedBoundaries(string fee)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>();
            var invalid = Data(); invalid.Name = " ";
            Assert.False((await service.SubmitApplicationAsync("customer", invalid)).Succeeded);
            invalid = Data(); invalid.DeliveryFee = 1.001m;
            Assert.False((await service.SubmitApplicationAsync("customer", invalid)).Succeeded);
            invalid = Data(); invalid.DeliveryFee = null;
            Assert.False((await service.SubmitApplicationAsync("customer", invalid)).Succeeded);
            var data = Data();
            data.Name = "  " + new string('А', 100) + "  ";
            data.Description = new string('Б', 1000);
            data.Address = new string('В', 300);
            data.PhoneNumber = "+123456789012345";
            data.DeliveryFee = decimal.Parse(fee, System.Globalization.CultureInfo.InvariantCulture);
            Assert.True((await service.SubmitApplicationAsync("customer", data)).Succeeded);
            await using var db = database.Context();
            var restaurant = await db.Restaurants.SingleAsync();
            Assert.Equal(100, restaurant.Name.Length);
            Assert.Equal(data.DeliveryFee, restaurant.DeliveryFee);
        }

        [Fact]
        public async Task CachedCookies_DoNotBypassLiveEligibilityOrAdminIsolation()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            using var customer = await LoginAsync(factory, "customer");
            var fields = Fields();
            fields["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(customer, "/RestaurantApplications");
            await using (var db = database.Context())
            {
                (await db.Users.SingleAsync(u => u.Id == "customer")).IsBlockPending = true;
                await db.SaveChangesAsync();
            }
            using (var refused = await customer.PostAsync("/RestaurantApplications/Create", new FormUrlEncodedContent(fields)))
            {
                Assert.Equal(HttpStatusCode.Redirect, refused.StatusCode);
                Assert.Contains("AccessDenied", refused.Headers.Location!.ToString());
            }
            using var admin = await LoginAsync(factory, "admin");
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                Assert.True((await users.AddToRoleAsync((await users.FindByIdAsync("admin"))!, RoleNames.Customer)).Succeeded);
            }
            using var denied = await admin.GetAsync("/Admin/RestaurantApplications");
            Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
            Assert.Contains("AccessDenied", denied.Headers.Location!.ToString());
            await using var read = database.Context();
            Assert.Empty(await read.Restaurants.ToListAsync());
        }

        [Fact]
        public async Task FreshServiceScope_ChecksAccountEligibilityBeforeReview()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>();
            Assert.True((await service.SubmitApplicationAsync("customer", Data())).Succeeded);
            var details = (await service.OwnAsync("customer"))!;
            await using (var db = database.Context())
            {
                (await db.Users.SingleAsync(u => u.Id == "customer")).IsActive = false;
                await db.SaveChangesAsync();
            }
            await using var reviewScope = factory.Services.CreateAsyncScope();
            var reviewer = reviewScope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>();
            Assert.False((await reviewer.ApproveApplicationAsync("admin", details.Id, details.RowVersion, "Valid review")).Succeeded);
            await using var read = database.Context();
            Assert.Equal(ApprovalStatus.Pending, (await read.Restaurants.SingleAsync()).ApprovalStatus);
            Assert.Single(await read.RestaurantApprovalHistories.ToListAsync());
        }


        [Fact]
        public async Task InvalidApplicationVersions_DoNotChangeStatusHistoryOrRoles()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            Assert.True((await SubmitAsync(factory)).Succeeded);
            foreach (var version in new[] { null, "", " ", "%%%", "AA==", "AAAAAAAAAA==", "AAAAAAAAAAAA" })
            {
                await using (var scope = factory.Services.CreateAsyncScope())
                {
                    var service = scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>();
                    Assert.False((await service.ApproveApplicationAsync("admin", 1, version!, "Valid approval")).Succeeded);
                }
                await using (var scope = factory.Services.CreateAsyncScope())
                {
                    var service = scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>();
                    Assert.False((await service.RejectApplicationAsync("admin", 1, version!, "Valid rejection")).Succeeded);
                }
            }
            await using (var read = database.Context())
            {
                Assert.Equal(ApprovalStatus.Pending, (await read.Restaurants.SingleAsync()).ApprovalStatus);
                Assert.Single(await read.RestaurantApprovalHistories.ToListAsync());
                var roleId = (await read.Roles.SingleAsync(role => role.Name == RoleNames.Restaurant)).Id;
                Assert.False(await read.UserRoles.AnyAsync(role => role.UserId == "customer" && role.RoleId == roleId));
            }
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>();
                var pending = (await service.AdminDetailsAsync("admin", 1))!;
                Assert.True((await service.RejectApplicationAsync("admin", 1, pending.RowVersion, "Valid rejection")).Succeeded);
            }
            foreach (var version in new[] { null, "", " ", "%%%", "AA==", "AAAAAAAAAA==", "AAAAAAAAAAAA" })
            {
                await using var scope = factory.Services.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>();
                Assert.False((await service.ResubmitApplicationAsync("customer", 1, version!, Data())).Succeeded);
            }
            await using var finalRead = database.Context();
            Assert.Equal(ApprovalStatus.Rejected, (await finalRead.Restaurants.SingleAsync()).ApprovalStatus);
            Assert.Equal(2, await finalRead.RestaurantApprovalHistories.CountAsync());
        }

        private static RestaurantApplicationInputDto Data()
        {
            return new RestaurantApplicationInputDto { Name = "Synthetic restaurant", Description = "Synthetic restaurant description", Address = "Synthetic address", PhoneNumber = "+359 88-123-4567", DeliveryAreaId = 1, DeliveryFee = 2.50m };
        }

        private static Dictionary<string, string> Fields()
        {
            return new Dictionary<string, string> { ["Form.Name"] = "Synthetic restaurant", ["Form.Description"] = "Synthetic restaurant description", ["Form.Address"] = "Synthetic address", ["Form.PhoneNumber"] = "+359 88-123-4567", ["Form.DeliveryAreaId"] = "1", ["Form.DeliveryFee"] = "2.50" };
        }

        private static async Task SetupAsync(SqlTestDatabase database, WebApplicationFactory<DishDrop.Web.Program> factory)
        {
            await IdentityRegistrationTests.ProvisionRolesAsync(database);
            await using var db = database.Context();
            db.DeliveryAreas.Add(new DeliveryArea { Name = "Synthetic active", NormalizedName = "SYNTHETIC ACTIVE" });
            db.DeliveryAreas.Add(new DeliveryArea { Name = "Synthetic inactive", NormalizedName = "SYNTHETIC INACTIVE", IsActive = false });
            await db.SaveChangesAsync();
            await AddUserAsync(factory, "customer", new[] { RoleNames.Customer });
            await AddUserAsync(factory, "other", new[] { RoleNames.Customer });
            await AddUserAsync(factory, "admin", new[] { RoleNames.Admin });
        }

        private static async Task AddUserAsync(WebApplicationFactory<DishDrop.Web.Program> factory, string id, string[] roles, string? email = null)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser { Id = id, Email = email ?? id + "@example.invalid", UserName = email ?? id + "@example.invalid", FirstName = "Synthetic", LastName = "Test" };
            Assert.True((await manager.CreateAsync(user, "Abcdefg1")).Succeeded);
            Assert.True((await manager.AddToRolesAsync(user, roles)).Succeeded);
        }

        private static async Task<HttpClient> LoginAsync(WebApplicationFactory<DishDrop.Web.Program> factory, string id)
        {
            var client = IdentityRegistrationTests.Client(factory);
            using var response = await IdentityRegistrationTests.PostAsync(client, "/Identity/Account/Login", new Dictionary<string, string> { ["Input.Email"] = id + "@example.invalid", ["Input.Password"] = "Abcdefg1" });
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            return client;
        }

        private static async Task<RestaurantOperationResultDto> SubmitAsync(WebApplicationFactory<DishDrop.Web.Program> factory, string id = "customer")
        {
            await using var scope = factory.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>().SubmitApplicationAsync(id, Data());
        }

        private static async Task SetConflictAsync(SqlTestDatabase database, WebApplicationFactory<DishDrop.Web.Program> factory, string conflict)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = (await users.FindByIdAsync("customer"))!;
            if (conflict == "Courier" || conflict == "Admin") { Assert.True((await users.AddToRoleAsync(user, conflict)).Succeeded); }
            if (conflict == "NoCustomer") { Assert.True((await users.RemoveFromRoleAsync(user, RoleNames.Customer)).Succeeded); }
            await using var db = database.Context();
            var stored = await db.Users.SingleAsync(u => u.Id == "customer");
            if (conflict == "Inactive") { stored.IsActive = false; }
            if (conflict == "PendingBlock") { stored.IsBlockPending = true; }
            if (conflict.StartsWith("Profile"))
            {
                db.CourierProfiles.Add(new CourierProfile { UserId = "customer", ApprovalStatus = Enum.Parse<ApprovalStatus>(conflict[7..]) });
            }
            await db.SaveChangesAsync();
        }

        private static string Version(string html)
        {
            return WebUtility.HtmlDecode(Regex.Match(html, "name=\"Review.RowVersion\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
        }

        private static async Task<HttpResponseMessage> ReviewHttpAsync(HttpClient client, string action, string version, string reason)
        {
            var fields = new Dictionary<string, string> { ["Review.RowVersion"] = version, ["Review.Reason"] = reason,
                ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(client, "/Admin/RestaurantApplications/Details/1") };
            return await client.PostAsync("/Admin/RestaurantApplications/" + action + "/1", new FormUrlEncodedContent(fields));
        }

        public sealed class WriteThenFailRoleManager : UserManager<ApplicationUser>
        {
            public WriteThenFailRoleManager(IUserStore<ApplicationUser> store, Microsoft.Extensions.Options.IOptions<IdentityOptions> options,
                IPasswordHasher<ApplicationUser> hasher, IEnumerable<IUserValidator<ApplicationUser>> validators,
                IEnumerable<IPasswordValidator<ApplicationUser>> passwordValidators, ILookupNormalizer normalizer,
                IdentityErrorDescriber errors, IServiceProvider services, Microsoft.Extensions.Logging.ILogger<UserManager<ApplicationUser>> logger)
                : base(store, options, hasher, validators, passwordValidators, normalizer, errors, services, logger)
            {
            }

            public override async Task<IdentityResult> AddToRoleAsync(ApplicationUser user, string role)
            {
                Assert.True((await base.AddToRoleAsync(user, role)).Succeeded);
                return IdentityResult.Failed(new IdentityError { Description = "Synthetic failure after membership write" });
            }
        }
    }
}
