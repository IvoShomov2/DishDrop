using System.Net;
using System.Text.RegularExpressions;
using DishDrop.Core.Services.Accounts;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Seeding;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class IdentityRegistrationTests
    {
        [Fact]
        public async Task PublicRegistration_TrimsTextPreservesPasswordAndGivesOnlyCustomer()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await ProvisionRolesAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = Client(factory);
            var fields = RegistrationFields();
            fields["Input.FirstName"] = "  Тест  "; fields["Input.LastName"] = "  Клиент  ";
            fields["Input.Email"] = "  Customer@Example.Invalid  ";
            fields["Input.Password"] = " Aa123456 "; fields["Input.ConfirmPassword"] = fields["Input.Password"];
            fields["Input.Role"] = "Admin"; fields["Input.Roles[0]"] = "Restaurant";
            fields["Input.IsActive"] = "false"; fields["Input.IsBlockPending"] = "true";
            fields["Input.EmailConfirmed"] = "true"; fields["Role"] = "Admin";
            using var response = await PostAsync(client, "/Identity/Account/Register?returnUrl=https%3A%2F%2Foutside.example", fields);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode); Assert.Equal("/", response.Headers.Location!.ToString());
            await using var scope = factory.Services.CreateAsyncScope();
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = (await manager.FindByEmailAsync("Customer@Example.Invalid"))!;
            Assert.Equal("Тест", user.FirstName); Assert.Equal("Клиент", user.LastName);
            Assert.Equal("Customer@Example.Invalid", user.Email); Assert.False(user.EmailConfirmed);
            Assert.True(user.IsActive); Assert.False(user.IsBlockPending);
            Assert.Equal(new[] { RoleNames.Customer }, await manager.GetRolesAsync(user));
            Assert.True(await manager.CheckPasswordAsync(user, fields["Input.Password"]));
            Assert.False(await manager.CheckPasswordAsync(user, fields["Input.Password"].Trim()));
            using var profile = await client.GetAsync("/Identity/Account/Manage");
            Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        }

        [Theory]
        [InlineData("Input.FirstName", " ")]
        [InlineData("Input.FirstName", "A")]
        [InlineData("Input.LastName", "A")]
        [InlineData("Input.Email", "not-email")]
        [InlineData("Input.Email", "")]
        [InlineData("Input.Password", "Aa12345")]
        [InlineData("Input.Password", "abcdefgh1")]
        [InlineData("Input.Password", "ABCDEFGH1")]
        [InlineData("Input.Password", "Abcdefgh")]
        [InlineData("Input.ConfirmPassword", "different")]
        public async Task InvalidInput_IsRejectedWithoutCreatingAccounts(string key, string value)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await ProvisionRolesAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = Client(factory);
            var fields = RegistrationFields(); fields[key] = value;
            if (key == "Input.Password") fields["Input.ConfirmPassword"] = value;
            using var response = await PostAsync(client, "/Identity/Account/Register", fields);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            await using var db = database.Context(); Assert.Empty(await db.Users.ToListAsync());
            Assert.Empty(await db.UserRoles.ToListAsync());
            Assert.DoesNotContain("value=\"" + fields["Input.Password"] + "\"", await response.Content.ReadAsStringAsync());
        }

        [Theory]
        [InlineData("Input.FirstName", 51)]
        [InlineData("Input.LastName", 51)]
        [InlineData("Input.Email", 255)]
        [InlineData("Input.Password", 101)]
        public async Task OverlengthInput_IsRejected(string key, int length)
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await ProvisionRolesAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString); using var client = Client(factory);
            var fields = RegistrationFields(); fields[key] = key == "Input.Email" ? new string('a', length - 12) + "@example.org" : "Aa1" + new string('x', length - 3);
            if (key == "Input.Password") fields["Input.ConfirmPassword"] = fields[key];
            using var response = await PostAsync(client, "/Identity/Account/Register", fields);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            await using var db = database.Context(); Assert.Empty(await db.Users.ToListAsync());
        }

        [Fact]
        public async Task Service_ValidatesEvenWhenCalledWithoutPageValidationAndMissingRoleCreatesNoUser()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IAccountService>();
            Assert.False((await service.RegisterCustomerAsync("A", "B", "bad", "weak")).Succeeded);
            Assert.False((await service.RegisterCustomerAsync("Test", "Customer", "new@example.invalid", "Abcdefg1")).Succeeded);
            await using var db = database.Context(); Assert.Empty(await db.Users.ToListAsync()); Assert.Empty(await db.Roles.ToListAsync());
        }

        [Fact]
        public async Task CustomerRoleAssignmentFailure_RollsBackCreatedUserAndMembership()
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await ProvisionRolesAsync(database);
            await using var original = new TestApplicationFactory(database.ConnectionString);
            await using var factory = original.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddScoped<UserManager<ApplicationUser>, FailingRoleUserManager>()));
            using var client = Client(factory);
            using var response = await PostAsync(client, "/Identity/Account/Register", RegistrationFields());
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            await using var db = database.Context(); Assert.Empty(await db.Users.ToListAsync()); Assert.Empty(await db.UserRoles.ToListAsync());
        }

        [Fact]
        public async Task DuplicateAndConcurrentDuplicateEmails_AreControlledAndCreateOnlyOneCustomer()
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await ProvisionRolesAsync(database);
            await using var original = new TestApplicationFactory(database.ConnectionString);
            var gate = new CreationGate();
            await using var factory = original.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            {
                s.AddSingleton(gate); s.AddScoped<IUserStore<ApplicationUser>, ConcurrentUserStore>();
            }));
            using var first = Client(factory); using var second = Client(factory);
            var path = "/Identity/Account/Register";
            var a = RegistrationFields(); var b = RegistrationFields(); b["Input.Email"] = a["Input.Email"].ToUpperInvariant();
            a["__RequestVerificationToken"] = await TokenAsync(first, path);
            b["__RequestVerificationToken"] = await TokenAsync(second, path);
            var responses = await Task.WhenAll(first.PostAsync(path, new FormUrlEncodedContent(a)), second.PostAsync(path, new FormUrlEncodedContent(b)));
            try
            {
                Assert.True(responses.Count(r => r.StatusCode == HttpStatusCode.Redirect) == 1, gate.Failure);
                Assert.True(responses.Count(r => r.StatusCode == HttpStatusCode.OK || r.StatusCode == HttpStatusCode.InternalServerError) == 1, gate.Failure);
            }
            finally { foreach (var response in responses) response.Dispose(); }
            Assert.Equal(2, gate.Entries);
            using var third = Client(original);
            using var duplicate = await PostAsync(third, path, RegistrationFields());
            Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
            await using var db = database.Context(); Assert.Single(await db.Users.ToListAsync());
            var membership = await db.UserRoles.SingleAsync();
            Assert.Equal(RoleNames.Customer, (await db.Roles.SingleAsync(r => r.Id == membership.RoleId)).Name);
        }

        [Fact]
        public async Task Registration_DoesNotMutateUnrelatedExistingAccount()
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await ProvisionRolesAsync(database);
            const string snapshotSql = "SELECT (SELECT * FROM AspNetUsers WHERE Id=N'existing-account' FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]";
            string before;
            await using (var db = database.Context())
            {
                var user = new ApplicationUser
                {
                    Id = "existing-account",
                    FirstName = "Existing",
                    LastName = "Account",
                    Email = "existing@example.invalid",
                    NormalizedEmail = "EXISTING@EXAMPLE.INVALID",
                    IsActive = false,
                    IsBlockPending = true,
                    EmailConfirmed = false,
                    PasswordHash = "synthetic-hash",
                    SecurityStamp = "synthetic-security",
                    ConcurrencyStamp = "synthetic-concurrency"
                };
                db.Add(user); await db.SaveChangesAsync(); before = await db.Database.SqlQueryRaw<string>(snapshotSql).SingleAsync();
            }
            await using var factory = new TestApplicationFactory(database.ConnectionString); using var client = Client(factory);
            using var response = await PostAsync(client, "/Identity/Account/Register", RegistrationFields());
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            await using var read = database.Context();
            Assert.Equal(before, await read.Database.SqlQueryRaw<string>(snapshotSql).SingleAsync());
            Assert.False(await read.UserRoles.AnyAsync(r => r.UserId == "existing-account"));
        }

        [Fact]
        public async Task MaximumLengthsAndTrimmedNames_AreAcceptedWithLocalReturnUrl()
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await ProvisionRolesAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString); using var client = Client(factory);
            var fields = RegistrationFields();
            fields["Input.FirstName"] = "  " + new string('А', 50) + "  "; fields["Input.LastName"] = new string('Б', 50);
            fields["Input.Email"] = new string('a', 64) + "@" + new string('b', 63) + "." + new string('c', 63) + "." + new string('d', 57) + ".org";
            fields["Input.Password"] = "Aa1" + new string('x', 97); fields["Input.ConfirmPassword"] = fields["Input.Password"];
            Assert.Equal(254, fields["Input.Email"].Length);
            using var response = await PostAsync(client, "/Identity/Account/Register?returnUrl=%2FHome%2FPrivacy", fields);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode); Assert.Equal("/Home/Privacy", response.Headers.Location!.ToString());
            await using var db = database.Context(); var user = await db.Users.SingleAsync(); Assert.Equal(50, user.FirstName.Length); Assert.Equal(50, user.LastName.Length);
        }

        [Theory]
        [InlineData("o'connor@example.invalid")]
        [InlineData("customer%tag@example.invalid")]
        public async Task ValidEmail_IsNotRejectedByUsernameOnlyCharacterRules(string email)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await ProvisionRolesAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = Client(factory);
            var fields = RegistrationFields();
            fields["Input.Email"] = email;
            using var response = await PostAsync(client, "/Identity/Account/Register", fields);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            await using var db = database.Context();
            Assert.Equal(email, (await db.Users.SingleAsync()).Email);
        }

        internal static HttpClient Client(WebApplicationFactory<DishDrop.Web.Program> factory)
        {
            return factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        }

        internal static Dictionary<string, string> RegistrationFields()
        {
            return new Dictionary<string, string>
            {
                ["Input.FirstName"] = "Test",
                ["Input.LastName"] = "Customer",
                ["Input.Email"] = "registration@example.invalid",
                ["Input.Password"] = "Abcdefg1",
                ["Input.ConfirmPassword"] = "Abcdefg1"
            };
        }

        internal static async Task ProvisionRolesAsync(SqlTestDatabase database)
        {
            await using var provider = database.Services(); await using var scope = provider.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedRolesAsync();
        }

        internal static async Task<string> TokenAsync(HttpClient client, string path)
        {
            var html = await client.GetStringAsync(path);
            var token = WebUtility.HtmlDecode(Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
            Assert.NotEmpty(token); return token;
        }

        internal static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, Dictionary<string, string> fields)
        {
            fields["__RequestVerificationToken"] = await TokenAsync(client, path);
            return await client.PostAsync(path, new FormUrlEncodedContent(fields));
        }

        public sealed class CreationGate
        {
            private int entries;
            private readonly TaskCompletionSource release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            public int Entries => entries;
            public string Failure { get; set; } = "No store exception captured";
            public async Task EnterAsync()
            {
                if (Interlocked.Increment(ref entries) == 2) release.TrySetResult();
                await release.Task.WaitAsync(TimeSpan.FromSeconds(15));
            }
        }

        public sealed class ConcurrentUserStore : UserStore<ApplicationUser, IdentityRole, ApplicationDbContext, string>
        {
            private readonly CreationGate gate;
            public ConcurrentUserStore(ApplicationDbContext db, CreationGate gate) : base(db) { this.gate = gate; }
            public override async Task<IdentityResult> CreateAsync(ApplicationUser user, CancellationToken ct = default)
            {
                await gate.EnterAsync();
                try { return await base.CreateAsync(user, ct); }
                catch (Exception error)
                {
                    var details = new List<string>();
                    for (Exception? e = error; e != null; e = e.InnerException)
                    {
                        details.Add(e.GetType().Name + (e is Microsoft.Data.SqlClient.SqlException sql ? ":" + sql.Number : ""));
                    }
                    gate.Failure = string.Join(" -> ", details);
                    throw;
                }
            }
        }

        public sealed class FailingRoleUserManager : UserManager<ApplicationUser>
        {
            public FailingRoleUserManager(IUserStore<ApplicationUser> store, IOptions<IdentityOptions> options, IPasswordHasher<ApplicationUser> hasher,
                IEnumerable<IUserValidator<ApplicationUser>> userValidators, IEnumerable<IPasswordValidator<ApplicationUser>> passwordValidators,
                ILookupNormalizer normalizer, IdentityErrorDescriber errors, IServiceProvider services, ILogger<UserManager<ApplicationUser>> logger)
                : base(store, options, hasher, userValidators, passwordValidators, normalizer, errors, services, logger) { }
            public override Task<IdentityResult> AddToRoleAsync(ApplicationUser user, string role)
            {
                return Task.FromResult(IdentityResult.Failed(new IdentityError { Code = "SyntheticRoleFailure", Description = "Synthetic role assignment failure" }));
            }
        }
    }
}
