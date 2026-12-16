using System.Net;
using System.Text.RegularExpressions;
using DishDrop.Core.DTOs.Accounts;
using DishDrop.Core.Services.Accounts;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class CustomerAccountTests
    {
        [Fact]
        public async Task Profile_UpdatesOnlyOwnedEditableFields_AndTrimsBeforeValidation()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            string hash;
            string stamp;
            await using (var before = database.Context())
            {
                var user = await before.Users.SingleAsync(user => user.Id == "one");
                hash = user.PasswordHash!;
                stamp = user.SecurityStamp!;
            }
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            await LoginAsync(client);
            var fields = ProfileFields();
            fields["Input.FirstName"] = "  " + new string('A', 50) + "  ";
            fields["Input.LastName"] = "  Иванова  ";
            fields["Input.PhoneNumber"] = "  +359 888-123-456  ";
            fields["Input.Email"] = "forged@example.invalid";
            fields["Input.IsActive"] = "false";
            fields["Input.IsBlockPending"] = "true";
            fields["Input.UserId"] = "two";
            fields["Input.Roles"] = "Admin";
            using var response = await IdentityRegistrationTests.PostAsync(client, "/Identity/Account/Manage", fields);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            var html = WebUtility.HtmlDecode(await client.GetStringAsync("/Identity/Account/Manage"));
            Assert.Contains("Промените в профила са запазени.", html);
            Assert.Contains("one@example.invalid", html);
            Assert.Contains("readonly", html);
            await using var read = database.Context();
            var saved = await read.Users.SingleAsync(user => user.Id == "one");
            Assert.Equal(new string('A', 50), saved.FirstName);
            Assert.Equal("Иванова", saved.LastName);
            Assert.Equal("+359 888-123-456", saved.PhoneNumber);
            Assert.False(saved.PhoneNumberConfirmed);
            Assert.False(saved.EmailConfirmed);
            Assert.True(saved.IsActive);
            Assert.False(saved.IsBlockPending);
            Assert.Equal("one@example.invalid", saved.Email);
            Assert.Equal(hash, saved.PasswordHash);
            Assert.Equal(stamp, saved.SecurityStamp);
            Assert.Single(await read.UserRoles.Where(role => role.UserId == "one").ToListAsync());
            Assert.Equal("Synthetic", (await read.Users.SingleAsync(user => user.Id == "two")).FirstName);
        }

        [Theory]
        [InlineData("Input.FirstName", "")]
        [InlineData("Input.FirstName", " A ")]
        [InlineData("Input.FirstName", "overlength")]
        [InlineData("Input.LastName", " ")]
        [InlineData("Input.LastName", "A")]
        [InlineData("Input.LastName", "overlength")]
        [InlineData("Input.PhoneNumber", "123456")]
        [InlineData("Input.PhoneNumber", "1234567890123456")]
        [InlineData("Input.PhoneNumber", "+359abc123456")]
        public async Task Profile_InvalidInputIsRefusedWithoutSaving(string field, string value)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            await LoginAsync(client);
            var fields = ProfileFields();
            fields[field] = value == "overlength" ? new string('A', 51) : value;
            using var response = await IdentityRegistrationTests.PostAsync(client, "/Identity/Account/Manage", fields);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            Assert.Contains("field-validation-error", html);
            await using var read = database.Context();
            var user = await read.Users.SingleAsync(user => user.Id == "one");
            Assert.Equal("Synthetic", user.FirstName);
            Assert.Equal("Customer", user.LastName);
            Assert.Equal("+359888123456", user.PhoneNumber);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("1234567")]
        [InlineData("+123456789012345")]
        public async Task ProfileService_ValidatesDirectCalls_AndAllowsOptionalPhone(string? phone)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var scope = factory.Services.CreateAsyncScope();
            var accounts = scope.ServiceProvider.GetRequiredService<IAccountService>();
            Assert.Empty(await accounts.UpdateProfileAsync("one", "  Иван  ", "  Иванов  ", phone));
            await using var read = database.Context();
            var saved = await read.Users.SingleAsync(user => user.Id == "one");
            Assert.Equal("Иван", saved.FirstName);
            Assert.Equal(string.IsNullOrWhiteSpace(phone) ? null : phone, saved.PhoneNumber);
        }

        [Fact]
        public async Task ProfileService_InvalidDirectCallDoesNotMutateAccount()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var scope = factory.Services.CreateAsyncScope();
            var accounts = scope.ServiceProvider.GetRequiredService<IAccountService>();
            Assert.NotEmpty(await accounts.UpdateProfileAsync("one", "A", new string('B', 51), "not-a-phone"));
            await using var read = database.Context();
            Assert.Equal("Synthetic", (await read.Users.SingleAsync(user => user.Id == "one")).FirstName);
        }

        [Fact]
        public async Task Password_UsesIdentity_RejectsBadInputAndAntiforgery_AndKeepsPasswordsOutOfResponse()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            await LoginAsync(client);
            const string page = "/Identity/Account/Manage/ChangePassword";
            var fields = new Dictionary<string, string>
            {
                ["Input.OldPassword"] = "WrongPassword1",
                ["Input.NewPassword"] = "NewPassword2",
                ["Input.ConfirmPassword"] = "NewPassword2"
            };
            using (var csrf = await client.PostAsync(page, new FormUrlEncodedContent(fields)))
            {
                Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            }
            using (var invalid = await IdentityRegistrationTests.PostAsync(client, page, fields))
            {
                Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
                var html = await invalid.Content.ReadAsStringAsync();
                Assert.DoesNotContain("WrongPassword1", html);
                Assert.DoesNotContain("NewPassword2", html);
            }
            fields["Input.OldPassword"] = "Abcdefg1!";
            fields["Input.ConfirmPassword"] = "Mismatch3";
            using (var mismatch = await IdentityRegistrationTests.PostAsync(client, page, fields))
            {
                Assert.Equal(HttpStatusCode.OK, mismatch.StatusCode);
            }
            fields["Input.ConfirmPassword"] = "NewPassword2";
            using var changed = await IdentityRegistrationTests.PostAsync(client, page, fields);
            Assert.Equal(HttpStatusCode.Redirect, changed.StatusCode);
            await using var scope = factory.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByIdAsync("one");
            Assert.True(await users.CheckPasswordAsync(user!, "NewPassword2"));
            Assert.False(await users.CheckPasswordAsync(user!, "Abcdefg1!"));
            Assert.False(user!.EmailConfirmed);
        }

        [Fact]
        public async Task AddressHttpCrud_PreservesSafeInput_RejectsForeignIdsAndOverposting_AndConfirmsDelete()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            await LoginAsync(client);
            var fields = AddressFields();
            fields["UserId"] = "two";
            fields["Id"] = "900";
            fields["StreetAddress"] = "  Синтетична <b>улица</b> 12  ";
            using var added = await IdentityRegistrationTests.PostAsync(client, "/CustomerAddresses/Add", fields);
            Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
            int id;
            await using (var read = database.Context())
            {
                var address = await read.CustomerAddresses.SingleAsync();
                id = address.Id;
                Assert.Equal("one", address.UserId);
                Assert.Equal("Синтетична <b>улица</b> 12", address.StreetAddress);
                Assert.Equal("А", address.Entrance);
                Assert.Equal("2", address.Floor);
                Assert.Equal("5", address.Apartment);
            }
            var html = await client.GetStringAsync("/CustomerAddresses");
            Assert.Contains("&lt;b&gt;", html);
            Assert.DoesNotContain("<b>улица</b>", html);
            Assert.Contains("А", WebUtility.HtmlDecode(html));
            using var other = IdentityRegistrationTests.Client(factory);
            await LoginAsync(other, "two");
            using (var foreignEdit = await other.GetAsync("/CustomerAddresses/Edit/" + id))
            {
                Assert.Equal(HttpStatusCode.NotFound, foreignEdit.StatusCode);
            }
            var foreignFields = AddressFields();
            foreignFields["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(other, "/CustomerAddresses/Add");
            using (var foreignEdit = await other.PostAsync("/CustomerAddresses/Edit/" + id, new FormUrlEncodedContent(foreignFields)))
            {
                Assert.Equal(HttpStatusCode.NotFound, foreignEdit.StatusCode);
            }
            using (var foreignDelete = await other.PostAsync("/CustomerAddresses/Delete/" + id, new FormUrlEncodedContent(foreignFields)))
            {
                Assert.Equal(HttpStatusCode.NotFound, foreignDelete.StatusCode);
            }
            fields.Remove("Id");
            fields["StreetAddress"] = "Променена синтетична улица 25";
            fields["DeliveryAreaId"] = "2";
            using var edited = await IdentityRegistrationTests.PostAsync(client, "/CustomerAddresses/Edit/" + id, fields);
            Assert.Equal(HttpStatusCode.Redirect, edited.StatusCode);
            using (var csrf = await client.PostAsync("/CustomerAddresses/Delete/" + id, new FormUrlEncodedContent(new Dictionary<string, string>())))
            {
                Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            }
            var confirmation = await client.GetStringAsync("/CustomerAddresses/Delete/" + id);
            Assert.Contains("Променена синтетична улица 25", WebUtility.HtmlDecode(confirmation));
            await using (var beforeDelete = database.Context())
            {
                Assert.Single(await beforeDelete.CustomerAddresses.ToListAsync());
            }
            using var deleted = await IdentityRegistrationTests.PostAsync(client, "/CustomerAddresses/Delete/" + id, new Dictionary<string, string>());
            Assert.Equal(HttpStatusCode.Redirect, deleted.StatusCode);
            await using var final = database.Context();
            Assert.Empty(await final.CustomerAddresses.ToListAsync());
        }

        [Theory]
        [InlineData("StreetAddress", " ")]
        [InlineData("StreetAddress", "abcd")]
        [InlineData("StreetAddress", "long")]
        [InlineData("Entrance", "long")]
        [InlineData("Floor", "long")]
        [InlineData("Apartment", "long")]
        [InlineData("DeliveryInstructions", "long")]
        [InlineData("DeliveryAreaId", "0")]
        [InlineData("DeliveryAreaId", "999")]
        [InlineData("DeliveryAreaId", "3")]
        [InlineData("DeliveryAreaId", "malformed")]
        public async Task AddressInput_RejectsInvalidFieldsAndDistricts(string field, string value)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            await LoginAsync(client);
            var fields = AddressFields();
            var length = field == "StreetAddress" ? 201 : field == "DeliveryInstructions" ? 501 : 21;
            fields[field] = value == "long" ? new string('x', length) : value;
            using var response = await IdentityRegistrationTests.PostAsync(client, "/CustomerAddresses/Add", fields);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            Assert.Contains(fields["StreetAddress"].Trim(), html);
            await using var read = database.Context();
            Assert.Empty(await read.CustomerAddresses.ToListAsync());
        }

        [Theory]
        [InlineData("Customer", true)]
        [InlineData("Restaurant", true)]
        [InlineData("Courier", true)]
        [InlineData("Admin", false)]
        [InlineData("Both", false)]
        [InlineData("NoCustomer", false)]
        [InlineData("Inactive", false)]
        [InlineData("PendingBlock", false)]
        public async Task AddressService_EnforcesLiveEligibilityForEveryOperation(string state, bool allowed)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            int id;
            await using (var db = database.Context())
            {
                var address = new CustomerAddress { UserId = "one", DeliveryAreaId = 1, StreetAddress = "Synthetic street 12" };
                db.Add(address);
                await db.SaveChangesAsync();
                id = address.Id;
                var user = await db.Users.SingleAsync(user => user.Id == "one");
                if (state == "Inactive") user.IsActive = false;
                if (state == "PendingBlock") user.IsBlockPending = true;
                if (state == "NoCustomer") db.UserRoles.RemoveRange(await db.UserRoles.Where(role => role.UserId == "one").ToListAsync());
                foreach (var role in new[] { RoleNames.Restaurant, RoleNames.Courier, RoleNames.Admin })
                {
                    if (state == role || (state == "Both" && role != RoleNames.Admin))
                    {
                        db.UserRoles.Add(new IdentityUserRole<string> { UserId = "one", RoleId = (await db.Roles.SingleAsync(r => r.Name == role)).Id });
                    }
                }
                await db.SaveChangesAsync();
            }
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<ICustomerAddressService>();
                Assert.Equal(allowed, (await service.GetAddressesAsync("one")).Count == 1);
                Assert.Equal(allowed, await service.GetAddressAsync("one", id) != null);
                Assert.Null(await service.GetAddressAsync("two", id));
            }
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<ICustomerAddressService>();
                var error = await service.EditAddressAsync("one", id, AddressInput());
                Assert.Equal(allowed, error == null);
            }
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<ICustomerAddressService>();
                var error = await service.AddAddressAsync("one", AddressInput());
                Assert.Equal(allowed, error == null);
            }
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<ICustomerAddressService>();
                var error = await service.DeleteAddressAsync("one", id);
                Assert.Equal(allowed, error == null);
            }
        }

        [Fact]
        public async Task SelectedSavedAddress_UsesCurrentDataAndCoverage_ThenInvalidatesAfterDeletion()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            int id;
            await using (var db = database.Context())
            {
                db.Users.Add(new ApplicationUser { Id = "owner", FirstName = "Catalog", LastName = "Owner" });
                var restaurant = new Restaurant
                {
                    OwnerId = "owner", DeliveryAreaId = 1, Name = "Coverage restaurant", Slug = "coverage",
                    Description = "Synthetic catalog fixture", Address = "Synthetic restaurant street 1", PhoneNumber = "1234567",
                    ApprovalStatus = ApprovalStatus.Approved, DeliveryFee = 2m
                };
                db.Add(restaurant);
                db.RestaurantDeliveryAreas.Add(new RestaurantDeliveryArea { Restaurant = restaurant, DeliveryAreaId = 2 });
                var address = new CustomerAddress { UserId = "one", DeliveryAreaId = 1, StreetAddress = "First synthetic street 12" };
                db.Add(address);
                await db.SaveChangesAsync();
                id = address.Id;
            }
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            await LoginAsync(client);
            using var selected = await SelectSavedAsync(client, id);
            Assert.Equal(HttpStatusCode.Redirect, selected.StatusCode);
            Assert.Equal("/Restaurants", selected.Headers.Location!.ToString());
            var first = WebUtility.HtmlDecode(await client.GetStringAsync("/Restaurants"));
            Assert.Contains("First synthetic street 12", first);
            Assert.DoesNotContain("Coverage restaurant", first);
            await using (var db = database.Context())
            {
                var address = await db.CustomerAddresses.SingleAsync();
                address.StreetAddress = "Updated synthetic street 20";
                address.DeliveryAreaId = 2;
                await db.SaveChangesAsync();
            }
            var updated = WebUtility.HtmlDecode(await client.GetStringAsync("/Restaurants"));
            Assert.Contains("Updated synthetic street 20", updated);
            Assert.DoesNotContain("First synthetic street 12", updated);
            Assert.Contains("Coverage restaurant", updated);
            await using (var db = database.Context())
            {
                db.Remove(await db.CustomerAddresses.SingleAsync());
                await db.SaveChangesAsync();
            }
            using var missing = await client.GetAsync("/Restaurants");
            Assert.Equal("/Restaurants/Location", missing.Headers.Location!.ToString());
        }

        [Fact]
        public async Task LogoutAndAccountSwitch_ClearManualAndSavedSelections_ButKeepDatabaseAddresses()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            int id;
            await using (var db = database.Context())
            {
                var address = new CustomerAddress { UserId = "one", DeliveryAreaId = 1, StreetAddress = "Private synthetic street 12" };
                db.Add(address);
                await db.SaveChangesAsync();
                id = address.Id;
            }
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            await LoginAsync(client);
            using (var selected = await SelectSavedAsync(client, id)) Assert.Equal(HttpStatusCode.Redirect, selected.StatusCode);
            var location = WebUtility.HtmlDecode(await client.GetStringAsync("/Restaurants/Location"));
            Assert.Contains("Private synthetic street 12", location);
            var logout = new Dictionary<string, string> { ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(client, "/Restaurants/Location") };
            using (var response = await client.PostAsync("/Identity/Account/Logout", new FormUrlEncodedContent(logout)))
            {
                Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            }
            using (var cleared = await client.GetAsync("/Restaurants")) Assert.Equal("/Restaurants/Location", cleared.Headers.Location!.ToString());
            await LoginAsync(client, "two");
            var second = WebUtility.HtmlDecode(await client.GetStringAsync("/Restaurants/Location"));
            Assert.DoesNotContain("Private synthetic street 12", second);
            using (var foreign = await SelectSavedAsync(client, id)) Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
            await using (var read = database.Context()) Assert.Single(await read.CustomerAddresses.ToListAsync());
            using (var manual = await IdentityRegistrationTests.PostAsync(client, "/Restaurants/Location", new Dictionary<string, string>
            {
                ["StreetAddress"] = "Temporary second street 25", ["DistrictId"] = "2"
            })) Assert.Equal(HttpStatusCode.Redirect, manual.StatusCode);
            // Sign in as a different account without logging out first, using the same browser session.
            await LoginAsync(client, "one");
            using var changedUser = await client.GetAsync("/Restaurants");
            Assert.Equal("/Restaurants/Location", changedUser.Headers.Location!.ToString());
        }

        [Fact]
        public async Task SavedSelection_RejectsInactiveDistrictAndAntiforgery_AndRechecksLiveAccount()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            int id;
            await using (var db = database.Context())
            {
                var address = new CustomerAddress { UserId = "one", DeliveryAreaId = 1, StreetAddress = "Private synthetic street 12" };
                db.Add(address);
                await db.SaveChangesAsync();
                id = address.Id;
            }
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            await LoginAsync(client);
            using (var csrf = await client.PostAsync("/Restaurants/Location/Saved", new FormUrlEncodedContent(new Dictionary<string, string> { ["id"] = id.ToString() })))
            {
                Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            }
            using (var selected = await SelectSavedAsync(client, id)) Assert.Equal(HttpStatusCode.Redirect, selected.StatusCode);
            await using (var db = database.Context())
            {
                (await db.DeliveryAreas.SingleAsync(area => area.Id == 1)).IsActive = false;
                await db.SaveChangesAsync();
            }
            using (var invalid = await client.GetAsync("/Restaurants")) Assert.Equal("/Restaurants/Location", invalid.Headers.Location!.ToString());
            using (var refused = await SelectSavedAsync(client, id)) Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
            await using (var db = database.Context())
            {
                (await db.Users.SingleAsync(user => user.Id == "one")).IsBlockPending = true;
                await db.SaveChangesAsync();
            }
            using var forbidden = await client.GetAsync("/CustomerAddresses");
            Assert.Contains("AccessDenied", forbidden.Headers.Location!.ToString());
        }

        [Fact]
        public async Task AddressEndpoints_RequireAuthenticationAndCustomer_AndManualSelectionRemainsAnonymous()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            using (var anonymous = await client.GetAsync("/CustomerAddresses")) Assert.Contains("Login", anonymous.Headers.Location!.ToString());
            using (var manual = await IdentityRegistrationTests.PostAsync(client, "/Restaurants/Location", new Dictionary<string, string>
            {
                ["StreetAddress"] = "Anonymous synthetic street 12", ["DistrictId"] = "1"
            })) Assert.Equal(HttpStatusCode.Redirect, manual.StatusCode);
            using (var list = await client.GetAsync("/Restaurants")) Assert.Equal(HttpStatusCode.OK, list.StatusCode);
            await LoginAsync(client, "admin");
            using (var admin = await client.GetAsync("/CustomerAddresses")) Assert.Contains("AccessDenied", admin.Headers.Location!.ToString());
            var profile = WebUtility.HtmlDecode(await client.GetStringAsync("/Identity/Account/Manage"));
            Assert.DoesNotContain("Към моите адреси", profile);
            await using var read = database.Context();
            Assert.Empty(await read.CustomerAddresses.ToListAsync());
        }

        [Fact]
        public async Task AddressService_RejectsInvalidDirectInputAndForeignMutations()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            int id;
            await using (var db = database.Context())
            {
                var address = new CustomerAddress { UserId = "one", DeliveryAreaId = 1, StreetAddress = "Preserved synthetic street 12" };
                db.Add(address);
                await db.SaveChangesAsync();
                id = address.Id;
            }
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            foreach (var input in new[]
            {
                new CustomerAddressInputDto { DeliveryAreaId = 1, StreetAddress = "x" },
                new CustomerAddressInputDto { DeliveryAreaId = 3, StreetAddress = "Valid synthetic street 12" },
                new CustomerAddressInputDto { DeliveryAreaId = 1, StreetAddress = "Valid synthetic street 12", Apartment = new string('x', 21) }
            })
            {
                await using var scope = factory.Services.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<ICustomerAddressService>();
                Assert.NotNull(await service.AddAddressAsync("one", input));
            }
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<ICustomerAddressService>();
                Assert.NotNull(await service.EditAddressAsync("two", id, AddressInput()));
                Assert.NotNull(await service.DeleteAddressAsync("two", id));
            }
            await using var read = database.Context();
            Assert.Equal("Preserved synthetic street 12", (await read.CustomerAddresses.SingleAsync()).StreetAddress);
        }

        [Fact]
        public async Task ManualSelection_ReplacesSavedReference_AndProfileAddressPostsRequireAntiforgery()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            int id;
            await using (var db = database.Context())
            {
                var address = new CustomerAddress { UserId = "one", DeliveryAreaId = 1, StreetAddress = "Saved synthetic street 12" };
                db.Add(address);
                await db.SaveChangesAsync();
                id = address.Id;
            }
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            await LoginAsync(client);
            foreach (var path in new[] { "/Identity/Account/Manage", "/CustomerAddresses/Add", "/CustomerAddresses/Edit/" + id })
            {
                using var csrf = await client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string>()));
                Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            }
            using (var selected = await SelectSavedAsync(client, id)) Assert.Equal(HttpStatusCode.Redirect, selected.StatusCode);
            using (var manual = await IdentityRegistrationTests.PostAsync(client, "/Restaurants/Location", new Dictionary<string, string>
            {
                ["StreetAddress"] = "Manual synthetic street 30", ["DistrictId"] = "2"
            })) Assert.Equal(HttpStatusCode.Redirect, manual.StatusCode);
            await using (var db = database.Context())
            {
                (await db.CustomerAddresses.SingleAsync()).StreetAddress = "Changed saved street 40";
                await db.SaveChangesAsync();
            }
            var html = WebUtility.HtmlDecode(await client.GetStringAsync("/Restaurants"));
            Assert.Contains("Manual synthetic street 30", html);
            Assert.DoesNotContain("Changed saved street 40", html);
            Assert.Contains("Лозенец", html);
        }

        [Fact]
        public async Task ProfileEmail_RemainsReadOnlyIncludingTheInheritedIdentityRoute()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            await LoginAsync(client);
            using (var page = await client.GetAsync("/Identity/Account/Manage/Email"))
            {
                Assert.Equal(HttpStatusCode.Redirect, page.StatusCode);
                Assert.Equal("/Identity/Account/Manage", page.Headers.Location!.ToString());
            }
            foreach (var handler in new[] { "ChangeEmail", "SendVerificationEmail" })
            {
                var fields = new Dictionary<string, string>
                {
                    ["Input.NewEmail"] = "forged@example.invalid",
                    ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(client, "/Identity/Account/Manage")
                };
                using var posted = await client.PostAsync("/Identity/Account/Manage/Email?handler=" + handler, new FormUrlEncodedContent(fields));
                Assert.Equal(HttpStatusCode.MethodNotAllowed, posted.StatusCode);
            }
            await using var read = database.Context();
            var user = await read.Users.SingleAsync(user => user.Id == "one");
            Assert.Equal("one@example.invalid", user.Email);
            Assert.False(user.EmailConfirmed);
        }

        private static Dictionary<string, string> ProfileFields()
        {
            return new Dictionary<string, string>
            {
                ["Input.FirstName"] = "Иван", ["Input.LastName"] = "Иванов", ["Input.PhoneNumber"] = ""
            };
        }

        private static Dictionary<string, string> AddressFields()
        {
            return new Dictionary<string, string>
            {
                ["DeliveryAreaId"] = "1", ["StreetAddress"] = "Synthetic street 12", ["Entrance"] = " А ",
                ["Floor"] = " 2 ", ["Apartment"] = " 5 ", ["DeliveryInstructions"] = " Synthetic directions "
            };
        }

        private static CustomerAddressInputDto AddressInput()
        {
            return new CustomerAddressInputDto { DeliveryAreaId = 1, StreetAddress = " Synthetic street 20 " };
        }

        private static async Task LoginAsync(HttpClient client, string id = "one")
        {
            using var response = await IdentityRegistrationTests.PostAsync(client, "/Identity/Account/Login", new Dictionary<string, string>
            {
                ["Input.Email"] = id + "@example.invalid", ["Input.Password"] = "Abcdefg1!"
            });
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        private static async Task<HttpResponseMessage> SelectSavedAsync(HttpClient client, int id)
        {
            var fields = new Dictionary<string, string>
            {
                ["id"] = id.ToString(),
                ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(client, "/Restaurants/Location")
            };
            return await client.PostAsync("/Restaurants/Location/Saved", new FormUrlEncodedContent(fields));
        }

        private static async Task SetupAsync(SqlTestDatabase database)
        {
            await using var provider = database.Services();
            await using var scope = provider.CreateAsyncScope();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in RoleNames.All)
            {
                Assert.True((await roles.CreateAsync(new IdentityRole(role))).Succeeded);
            }
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            foreach (var id in new[] { "one", "two", "admin" })
            {
                var user = new ApplicationUser
                {
                    Id = id, FirstName = "Synthetic", LastName = "Customer", Email = id + "@example.invalid",
                    UserName = id + "@example.invalid", PhoneNumber = "+359888123456", PhoneNumberConfirmed = true
                };
                Assert.True((await users.CreateAsync(user, "Abcdefg1!")).Succeeded);
                Assert.True((await users.AddToRoleAsync(user, id == "admin" ? RoleNames.Admin : RoleNames.Customer)).Succeeded);
            }
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.DeliveryAreas.AddRange(
                new DeliveryArea { Name = "Средец", NormalizedName = "СРЕДЕЦ" },
                new DeliveryArea { Name = "Лозенец", NormalizedName = "ЛОЗЕНЕЦ" },
                new DeliveryArea { Name = "Неактивен", NormalizedName = "НЕАКТИВЕН", IsActive = false });
            await db.SaveChangesAsync();
        }
    }
}
