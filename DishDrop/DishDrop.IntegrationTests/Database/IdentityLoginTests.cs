using System.Net;
using DishDrop.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class IdentityLoginTests
    {
        [Fact]
        public async Task UnconfirmedActiveExistingAccount_CanSignInWithoutRoleOrConfirmationChanges()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await AddUserAsync(database, true);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            using var response = await LoginAsync(client);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            using var profile = await client.GetAsync("/Identity/Account/Manage"); Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
            await using var db = database.Context(); var user = await db.Users.SingleAsync();
            Assert.False(user.EmailConfirmed); Assert.True(user.IsActive); Assert.False(user.IsBlockPending);
            Assert.Empty(await db.UserRoles.ToListAsync()); Assert.Empty(await db.Roles.ToListAsync());
        }

        [Theory]
        [InlineData(false, "Abcdefg1")]
        [InlineData(true, "WrongPassword1")]
        [InlineData(true, " Abcdefg1 ")]
        public async Task InactiveAccountsAndWrongCredentials_DoNotSignIn(bool active, string password)
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await AddUserAsync(database, active);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            using var response = await LoginAsync(client, password);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var profile = await client.GetAsync("/Identity/Account/Manage"); Assert.Equal(HttpStatusCode.Redirect, profile.StatusCode);
            await using var db = database.Context(); var user = await db.Users.SingleAsync();
            Assert.Equal(active, user.IsActive); Assert.False(user.EmailConfirmed); Assert.False(user.IsBlockPending);
            if (active) Assert.Equal(1, user.AccessFailedCount);
        }

        [Fact]
        public async Task RepeatedIncorrectCredentials_KeepIdentityLockoutProtection()
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await AddUserAsync(database, true);
            await using var factory = new TestApplicationFactory(database.ConnectionString); using var client = IdentityRegistrationTests.Client(factory);
            for (var i = 0; i < 5; i++)
            {
                using var failed = await LoginAsync(client, "WrongPassword1"); Assert.Equal(HttpStatusCode.OK, failed.StatusCode);
            }
            using var locked = await LoginAsync(client); Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
            await using var db = database.Context(); Assert.True((await db.Users.SingleAsync()).LockoutEnd > DateTimeOffset.UtcNow);
            using var profile = await client.GetAsync("/Identity/Account/Manage"); Assert.Equal(HttpStatusCode.Redirect, profile.StatusCode);
        }

        [Theory]
        [InlineData("https://outside.example/", "/")]
        [InlineData("//outside.example/", "/")]
        [InlineData("/\\outside.example/", "/")]
        [InlineData("/Home/Privacy", "/Home/Privacy")]
        public async Task Login_UsesOnlyLocalReturnUrls(string url, string expected)
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await AddUserAsync(database, true);
            await using var factory = new TestApplicationFactory(database.ConnectionString); using var client = IdentityRegistrationTests.Client(factory);
            using var response = await LoginAsync(client, returnUrl: url);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode); Assert.Equal(expected, response.Headers.Location!.ToString());
        }

        [Fact]
        public async Task Logout_IsPostOnlyRequiresAntiforgeryAndUsesLocalReturnUrl()
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await AddUserAsync(database, true);
            await using var factory = new TestApplicationFactory(database.ConnectionString); using var client = IdentityRegistrationTests.Client(factory);
            using var login = await LoginAsync(client); Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
            using var get = await client.GetAsync("/Identity/Account/Logout"); Assert.Equal(HttpStatusCode.MethodNotAllowed, get.StatusCode);
            using var invalid = await client.PostAsync("/Identity/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>()));
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            using var stillSignedIn = await client.GetAsync("/Identity/Account/Manage"); Assert.Equal(HttpStatusCode.OK, stillSignedIn.StatusCode);
            var token = await IdentityRegistrationTests.TokenAsync(client, "/");
            using var logout = await client.PostAsync("/Identity/Account/Logout?returnUrl=https%3A%2F%2Foutside.example", new FormUrlEncodedContent(
                new Dictionary<string, string> { { "__RequestVerificationToken", token } }));
            Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode); Assert.Equal("/", logout.Headers.Location!.ToString());
            using var signedOut = await client.GetAsync("/Identity/Account/Manage"); Assert.Equal(HttpStatusCode.Redirect, signedOut.StatusCode);
        }

        [Fact]
        public async Task MalformedRememberMe_IsRejectedWithoutSigningIn()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await AddUserAsync(database, true);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            using var response = await IdentityRegistrationTests.PostAsync(client, "/Identity/Account/Login",
                new Dictionary<string, string>
                {
                    ["Input.Email"] = "existing@example.invalid",
                    ["Input.Password"] = "Abcdefg1",
                    ["Input.RememberMe"] = "not-a-boolean"
                });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var profile = await client.GetAsync("/Identity/Account/Manage");
            Assert.Equal(HttpStatusCode.Redirect, profile.StatusCode);
            await using var db = database.Context();
            var user = await db.Users.SingleAsync();
            Assert.Equal(0, user.AccessFailedCount);
            Assert.False(user.EmailConfirmed);
        }

        private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string password = "Abcdefg1", string returnUrl = "/")
        {
            return IdentityRegistrationTests.PostAsync(client, "/Identity/Account/Login?returnUrl=" + Uri.EscapeDataString(returnUrl),
                new Dictionary<string, string> { { "Input.Email", "  EXISTING@EXAMPLE.INVALID  " }, { "Input.Password", password } });
        }

        private static async Task AddUserAsync(SqlTestDatabase database, bool active)
        {
            await using var db = database.Context();
            var user = new ApplicationUser
            {
                Id = "existing-account",
                FirstName = "Synthetic",
                LastName = "Account",
                Email = "existing@example.invalid",
                NormalizedEmail = "EXISTING@EXAMPLE.INVALID",
                UserName = "existing@example.invalid",
                NormalizedUserName = "EXISTING@EXAMPLE.INVALID",
                EmailConfirmed = false,
                IsActive = active,
                LockoutEnabled = true,
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString()
            };
            user.PasswordHash = new PasswordHasher<ApplicationUser>().HashPassword(user, "Abcdefg1");
            db.Add(user); await db.SaveChangesAsync();
        }
    }
}
