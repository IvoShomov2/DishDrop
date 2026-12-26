using System.Net;
using DishDrop.Core.DTOs.Restaurants;
using DishDrop.Core.Services.Restaurants;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class RestaurantMenuTests
    {
        [Fact]
        public async Task Categories_TrimNormalizeUniquenessAndEmptyDeletionIncludingInactiveDishes()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var parentVersion = await RestaurantVersionAsync(database);
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            Assert.True((await MutateAsync(factory, commandService => commandService.CreateCategoryAsync("owner", new MenuCategoryInputDto { Name = "  Супи  ", DisplayOrder = 7, IsActive = false }))).Succeeded);
            var updated = (await service.GetMenuAsync("owner"))!;
            Assert.Equal(parentVersion, await RestaurantVersionAsync(database));
            await using var read = database.Context();
            var category = await read.MenuCategories.SingleAsync(category => category.Name == "Супи");
            Assert.Equal("СУПИ", category.NormalizedName);
            Assert.Equal(7, category.DisplayOrder);
            Assert.False(category.IsActive);
            var duplicate = await MutateAsync(factory, commandService => commandService.CreateCategoryAsync("owner", new MenuCategoryInputDto { Name = "супи" }));
            Assert.False(duplicate.Succeeded);
            Assert.Contains("A category with this name already exists", duplicate.Error);
            var invalid = await MutateAsync(factory, commandService => commandService.EditCategoryAsync("owner", category.Id, new MenuCategoryInputDto { Name = " x " }));
            Assert.False(invalid.Succeeded);
            var main = updated.Categories.Single(category => category.Name == "Основни");
            var used = await MutateAsync(factory, commandService => commandService.DeleteCategoryAsync("owner", main.Id));
            Assert.False(used.Succeeded);
            Assert.Contains("Only empty categories", used.Error);
            Assert.True((await MutateAsync(factory, commandService => commandService.DeleteCategoryAsync("owner", category.Id))).Succeeded);
            Assert.False(await read.MenuCategories.AnyAsync(item => item.Id == category.Id));
            Assert.True(await read.Dishes.AnyAsync(dish => !dish.IsActive));
        }

        [Fact]
        public async Task CategoryConcurrency_UniquenessAndApprovedLastWriteWins()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            var results = await Task.WhenAll(CreateCategoryAsync(factory, "  Салати "), CreateCategoryAsync(factory, "салати"));
            Assert.Single(results, result => result.Succeeded);
            Assert.NotEmpty(Assert.Single(results, result => !result.Succeeded).Error!);
            var current = (await service.GetMenuAsync("owner"))!;
            var id = current.Categories.Single(category => category.Name == "Основни").Id;
            Assert.True((await MutateAsync(factory, commandService => commandService.EditCategoryAsync("owner", id, new MenuCategoryInputDto { Name = "Stale" }))).Succeeded);
            Assert.True((await MutateAsync(factory, commandService => commandService.EditCategoryAsync("owner", id, new MenuCategoryInputDto { Name = "  Нови основни ", IsActive = false, DisplayOrder = -1 }))).Succeeded);
            await using var read = database.Context();
            Assert.Single(await read.MenuCategories.Where(category => category.RestaurantId == 1 && category.NormalizedName == "САЛАТИ").ToListAsync());
            Assert.Equal("НОВИ ОСНОВНИ", (await read.MenuCategories.SingleAsync(category => category.Id == id)).NormalizedName);
        }

        [Fact]
        public async Task DishInput_RejectsInvalidLengthsPriceImageAndForeignCategory_AndPreservesExistingData()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            foreach (var invalid in new[]
            {
                new DishInputDto { MenuCategoryId = 1 },
                Input(name: " x "), Input(name: new string('n', 101)),
                Input(description: "  x  "), Input(description: new string('d', 1001)),
                Input(portion: "  "), Input(portion: new string('p', 51)),
                Input(price: 0), Input(price: -0.01m), Input(price: 1000), Input(price: 2.501m),
                Input(image: "javascript:alert(1)"), Input(image: "/relative"), Input(image: "https://example.invalid/" + new string('a', 2048)),
                Input(category: 2), Input(category: 9999)
            })
            {
                var result = await MutateAsync(factory, commandService => commandService.CreateDishAsync("owner", invalid));
                Assert.False(result.Succeeded);
                Assert.NotEmpty(result.Error!);
            }
            var missingPrice = Input(); missingPrice.Price = null;
            Assert.False((await MutateAsync(factory, commandService => commandService.CreateDishAsync("owner", missingPrice))).Succeeded);
            Assert.True((await MutateAsync(factory, commandService => commandService.CreateDishAsync("owner", Input(price: 0.01m, image: "http://example.invalid/test.png")))).Succeeded);
            Assert.True((await MutateAsync(factory, commandService => commandService.CreateDishAsync("owner", Input(price: 999.99m, name: new string('n', 100), description: new string('d', 1000), portion: new string('p', 50), image: "https://example.invalid/" + new string('a', 2048 - "https://example.invalid/".Length))))).Succeeded);
            var dish = (await service.GetMenuAsync("owner"))!.Categories.Single().Dishes.First(item => item.Name == "Legacy dish");
            Assert.False((await MutateAsync(factory, commandService => commandService.EditDishAsync("owner", dish.Id, dish.RowVersion, Input(category: 2)))).Succeeded);
            await using var db = database.Context();
            Assert.Equal(4, await db.Dishes.CountAsync());
            Assert.Equal(8.50m, (await db.Dishes.SingleAsync(item => item.Id == dish.Id)).Price);
        }

        [Fact]
        public async Task DishEdit_ExplicitValuesAndIndependentActivity_StaleAndConcurrentEdits()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var parentVersion = await RestaurantVersionAsync(database);
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            var before = (await service.GetMenuAsync("owner"))!;
            var original = Assert.Single(Assert.Single(before.Categories).Dishes);
            var input = Input(name: "  Ново ястие  ", description: "  Съдържа мляко.  ", portion: "  350 г  ");
            input.IsActive = true; input.IsAvailable = false; input.DisplayOrder = 8;
            Assert.True((await MutateAsync(factory, commandService => commandService.EditDishAsync("owner", original.Id, original.RowVersion, input))).Succeeded);
            var after = (await service.GetMenuAsync("owner"))!;
            var edited = Assert.Single(Assert.Single(after.Categories).Dishes);
            Assert.Equal("Ново ястие", edited.Name); Assert.Equal("Съдържа мляко.", edited.Description); Assert.Equal("350 г", edited.PortionText);
            Assert.True(edited.IsActive); Assert.False(edited.IsAvailable); Assert.Equal(8, edited.DisplayOrder);
            Assert.NotEqual(original.RowVersion, edited.RowVersion); Assert.Equal(parentVersion, await RestaurantVersionAsync(database));
            Assert.False((await MutateAsync(factory, commandService => commandService.DeleteDishAsync("owner", edited.Id, original.RowVersion))).Succeeded);
            Assert.False((await MutateAsync(factory, commandService => commandService.DeactivateDishAsync("owner", edited.Id, original.RowVersion))).Succeeded);
            var results = await Task.WhenAll(EditDishAsync(factory, edited.Id, edited.RowVersion, "First"), EditDishAsync(factory, edited.Id, edited.RowVersion, "Second"));
            Assert.Single(results, result => result.Succeeded);
            Assert.Single(results, result => !result.Succeeded);
            var latest = Assert.Single(Assert.Single((await service.GetMenuAsync("owner"))!.Categories).Dishes);
            Assert.True((await MutateAsync(factory, commandService => commandService.DeactivateDishAsync("owner", latest.Id, latest.RowVersion))).Succeeded);
            Assert.False(Assert.Single(Assert.Single((await service.GetMenuAsync("owner"))!.Categories).Dishes).IsActive);
        }

        [Theory]
        [InlineData("inactive")]
        [InlineData("pending-block")]
        [InlineData("admin")]
        [InlineData("courier")]
        [InlineData("candidate")]
        [InlineData("no-customer")]
        [InlineData("pending-restaurant")]
        [InlineData("rejected-restaurant")]
        [InlineData("suspended")]
        public async Task LiveEligibility_IsRecheckedForReadsAndEveryMutation(string restriction)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            var before = (await service.GetMenuAsync("owner"))!;
            var dish = Assert.Single(Assert.Single(before.Categories).Dishes);
            await using (var db = database.Context())
            {
                var user = await db.Users.SingleAsync(user => user.Id == "owner");
                var restaurant = await db.Restaurants.SingleAsync(restaurant => restaurant.Id == 1);
                if (restriction == "inactive") user.IsActive = false;
                if (restriction == "pending-block") user.IsBlockPending = true;
                if (restriction == "candidate") db.CourierProfiles.Add(new CourierProfile { UserId = "owner" });
                if (restriction == "pending-restaurant") restaurant.ApprovalStatus = ApprovalStatus.Pending;
                if (restriction == "rejected-restaurant") restaurant.ApprovalStatus = ApprovalStatus.Rejected;
                if (restriction == "suspended") restaurant.IsActive = false;
                await db.SaveChangesAsync();
            }
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var tracked = (await users.FindByIdAsync("owner"))!;
            if (restriction == "admin") Assert.True((await users.AddToRoleAsync(tracked, RoleNames.Admin)).Succeeded);
            if (restriction == "courier") Assert.True((await users.AddToRoleAsync(tracked, RoleNames.Courier)).Succeeded);
            if (restriction == "no-customer") Assert.True((await users.RemoveFromRoleAsync(tracked, RoleNames.Customer)).Succeeded);
            var readable = await service.GetMenuAsync("owner");
            if (restriction == "suspended") { Assert.NotNull(readable); Assert.False(readable.CanEdit); }
            else Assert.Null(readable);
            Assert.False((await MutateAsync(factory, commandService => commandService.CreateCategoryAsync("owner", new MenuCategoryInputDto { Name = "New" }))).Succeeded);
            Assert.False((await MutateAsync(factory, commandService => commandService.EditCategoryAsync("owner", 1, new MenuCategoryInputDto { Name = "New" }))).Succeeded);
            Assert.False((await MutateAsync(factory, commandService => commandService.DeleteCategoryAsync("owner", 1))).Succeeded);
            Assert.False((await MutateAsync(factory, commandService => commandService.CreateDishAsync("owner", Input()))).Succeeded);
            Assert.False((await MutateAsync(factory, commandService => commandService.EditDishAsync("owner", dish.Id, dish.RowVersion, Input()))).Succeeded);
            Assert.False((await MutateAsync(factory, commandService => commandService.DeleteDishAsync("owner", dish.Id, dish.RowVersion))).Succeeded);
            Assert.False((await MutateAsync(factory, commandService => commandService.DeactivateDishAsync("owner", dish.Id, dish.RowVersion))).Succeeded);
            await using var read = database.Context();
            Assert.Equal("Legacy dish", (await read.Dishes.SingleAsync(item => item.Id == dish.Id)).Name);
        }

        [Fact]
        public async Task CrossOwner_ReadWriteAndCategorySubstitution_AreRejected()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            var menu = (await service.GetMenuAsync("owner"))!;
            var foreignMenu = (await service.GetMenuAsync("other"))!;
            var foreignDish = Assert.Single(Assert.Single(foreignMenu.Categories).Dishes);
            Assert.False((await MutateAsync(factory, commandService => commandService.EditCategoryAsync("owner", 2, new MenuCategoryInputDto { Name = "Forged" }))).Succeeded);
            Assert.False((await MutateAsync(factory, commandService => commandService.DeleteCategoryAsync("owner", 2))).Succeeded);
            Assert.False((await MutateAsync(factory, commandService => commandService.EditDishAsync("owner", foreignDish.Id, foreignDish.RowVersion, Input()))).Succeeded);
            Assert.False((await MutateAsync(factory, commandService => commandService.DeleteDishAsync("owner", foreignDish.Id, foreignDish.RowVersion))).Succeeded);
            Assert.False((await MutateAsync(factory, commandService => commandService.DeactivateDishAsync("owner", foreignDish.Id, foreignDish.RowVersion))).Succeeded);
            using var client = await LoginAsync(factory, "owner");
            foreach (var url in new[] { "/Categories/2/Edit", "/Categories/2/Delete", "/Dishes/2", "/Dishes/2/Edit", "/Dishes/2/Delete", "/Dishes/2/Deactivate" })
            {
                using var response = await client.GetAsync("/MyRestaurant/Menu" + url);
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            }
            var html = WebUtility.HtmlDecode(await client.GetStringAsync("/MyRestaurant/Menu"));
            Assert.DoesNotContain("Foreign dish", html);
            Assert.Contains("No image", html);
            Assert.DoesNotMatch(@"<script\b[^>]*\bsrc=""[^""]*jquery\.validate", html);
        }

        [Fact]
        public async Task DeleteDish_CartRefusalExplicitDeactivationAndUnreferencedPhysicalDeletion()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            await using (var db = database.Context())
            {
                var cart = new Cart { UserId = "customer", RestaurantId = 1 };
                db.CartItems.Add(new CartItem { Cart = cart, DishId = 1, Quantity = 2 });
                await db.SaveChangesAsync();
            }
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            var dish = Assert.Single(Assert.Single((await service.GetMenuAsync("owner"))!.Categories).Dishes);
            var rejected = await MutateAsync(factory, commandService => commandService.DeleteDishAsync("owner", 1, dish.RowVersion));
            Assert.False(rejected.Succeeded); Assert.Contains("cart", rejected.Error);
            Assert.True((await MutateAsync(factory, commandService => commandService.DeactivateDishAsync("owner", 1, dish.RowVersion))).Succeeded);
            Assert.True((await MutateAsync(factory, commandService => commandService.CreateDishAsync("owner", Input(name: "Unreferenced")))).Succeeded);
            var free = (await service.GetMenuAsync("owner"))!.Categories.Single().Dishes.Single(item => item.Name == "Unreferenced");
            Assert.True((await MutateAsync(factory, commandService => commandService.DeleteDishAsync("owner", free.Id, free.RowVersion))).Succeeded);
            await using var read = database.Context();
            Assert.False(await read.Dishes.AnyAsync(item => item.Id == free.Id));
            Assert.Single(await read.CartItems.ToListAsync()); Assert.Single(await read.Carts.ToListAsync());
            Assert.False((await read.Dishes.SingleAsync(item => item.Id == 1)).IsActive);
        }

        [Fact]
        public async Task DeleteOrderedDish_PreservesEverySnapshotAndForeignKey()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            await using (var db = database.Context())
            {
                var order = new Order
                {
                    CustomerId = "customer", RestaurantId = 1, OrderNumber = "synthetic-order", CheckoutToken = Guid.NewGuid(), CheckoutRequestHash = new string('a', 64),
                    Subtotal = 17, DeliveryFee = 2.50m, TotalAmount = 19.50m, RestaurantNameSnapshot = "Original restaurant", PickupCitySnapshot = "София", PickupAddressSnapshot = "Synthetic address", PickupPhoneSnapshot = "0000000"
                };
                db.OrderItems.Add(new OrderItem { Order = order, DishId = 1, DishName = "Historic dish name", UnitPrice = 8.50m, Quantity = 2, LineTotal = 17 });
                db.OrderStatusHistories.Add(new OrderStatusHistory { Order = order, ToStatus = OrderStatus.New, Reason = "Synthetic history" });
                await db.SaveChangesAsync();
            }
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            var dish = Assert.Single(Assert.Single((await service.GetMenuAsync("owner"))!.Categories).Dishes);
            Assert.True(dish.HasOrders);
            Assert.True((await MutateAsync(factory, commandService => commandService.DeleteDishAsync("owner", 1, dish.RowVersion))).Succeeded);
            await using var read = database.Context();
            var item = await read.OrderItems.SingleAsync(); var orderAfter = await read.Orders.SingleAsync(); var preserved = await read.Dishes.SingleAsync(item => item.Id == 1);
            Assert.Equal(1, item.DishId); Assert.Equal("Historic dish name", item.DishName); Assert.Equal(8.50m, item.UnitPrice); Assert.Equal(2, item.Quantity); Assert.Equal(17m, item.LineTotal);
            Assert.Equal(19.50m, orderAfter.TotalAmount); Assert.Equal("Original restaurant", orderAfter.RestaurantNameSnapshot);
            Assert.Equal("Synthetic history", (await read.OrderStatusHistories.SingleAsync()).Reason);
            Assert.False(preserved.IsActive); Assert.Equal("Legacy dish", preserved.Name); Assert.Equal(8.50m, preserved.Price);
        }

        [Fact]
        public async Task HttpForms_WorkWithoutCustomScripts_PreserveBindingErrorsAndRejectOverposting()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            using var client = await LoginAsync(factory, "owner");
            var categoryHtml = await client.GetStringAsync("/MyRestaurant/Menu/Categories/Create");
            Assert.DoesNotContain("RestaurantVersion", categoryHtml);
            var createUrl = "/MyRestaurant/Menu/Dishes/Create";
            Assert.DoesNotContain("name=\"RowVersion\"", await client.GetStringAsync(createUrl));
            foreach (var key in new[] { "Price", "DisplayOrder", "MenuCategoryId" })
            {
                var fields = DishFields(); fields[key] = "malformed";
                using var rejected = await IdentityRegistrationTests.PostAsync(client, createUrl, fields);
                Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
                var html = WebUtility.HtmlDecode(await rejected.Content.ReadAsStringAsync());
                Assert.Contains("validation-summary-errors", html); Assert.Contains("Safe submitted name", html);
            }
            var valid = DishFields(); valid["OwnerId"] = "other"; valid["RestaurantId"] = "2"; valid["Id"] = "2"; valid["CreatedAtUtc"] = "2000-01-01";
            using (var saved = await IdentityRegistrationTests.PostAsync(client, createUrl, valid)) Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
            await using var read = database.Context();
            var dish = await read.Dishes.SingleAsync(dish => dish.Name == "Safe submitted name");
            Assert.Equal(1, dish.MenuCategoryId); Assert.True(dish.CreatedAtUtc > new DateTime(2026, 1, 1));
            Assert.Equal("Foreign dish", (await read.Dishes.SingleAsync(dish => dish.Id == 2)).Name);
            var invalid = DishFields(); invalid["MenuCategoryId"] = "2";
            using (var foreign = await IdentityRegistrationTests.PostAsync(client, createUrl, invalid)) Assert.Equal(HttpStatusCode.OK, foreign.StatusCode);
            foreach (var url in new[] { "/Categories/Create", "/Categories/1/Edit", "/Categories/1/Delete", "/Dishes/Create", "/Dishes/1/Edit", "/Dishes/1/Delete", "/Dishes/1/Deactivate" })
            {
                using var csrf = await client.PostAsync("/MyRestaurant/Menu" + url, new FormUrlEncodedContent(new Dictionary<string, string>()));
                Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            }
            var before = await read.Dishes.CountAsync();
            using (var confirmation = await client.GetAsync("/MyRestaurant/Menu/Dishes/1/Delete")) Assert.Equal(HttpStatusCode.OK, confirmation.StatusCode);
            Assert.Equal(before, await read.Dishes.CountAsync());
        }

        [Fact]
        public async Task HttpEntry_AnonymousRolesAndSuspendedRestaurant()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            using var anonymous = IdentityRegistrationTests.Client(factory);
            using (var response = await anonymous.GetAsync("/MyRestaurant/Menu")) Assert.Contains("Login", response.Headers.Location!.ToString());
            foreach (var id in new[] { "customer", "admin", "courier" })
            {
                using var client = await LoginAsync(factory, id);
                using var denied = await client.GetAsync("/MyRestaurant/Menu");
                Assert.Contains("AccessDenied", denied.Headers.Location!.ToString());
            }
            using var owner = await LoginAsync(factory, "owner");
            Assert.Contains(">Menu</a>", WebUtility.HtmlDecode(await owner.GetStringAsync("/MyRestaurant")));
            await using (var db = database.Context()) { (await db.Restaurants.SingleAsync(restaurant => restaurant.Id == 1)).IsActive = false; await db.SaveChangesAsync(); }
            var overview = WebUtility.HtmlDecode(await owner.GetStringAsync("/MyRestaurant/Menu"));
            Assert.Contains("read-only", overview); Assert.DoesNotContain("Add category", overview);
            using var edit = await owner.GetAsync("/MyRestaurant/Menu/Dishes/1/Edit");
            Assert.Contains("AccessDenied", edit.Headers.Location!.ToString());
        }

        [Fact]
        public async Task HttpCategoryAndDishEditsAndDeletion_PreserveTokensAndBindingErrors()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            using var client = await LoginAsync(factory, "owner");
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            var categoryFields = new Dictionary<string, string> { ["Name"] = "  Супи  ", ["DisplayOrder"] = "bad-order", ["IsActive"] = "false", ["RestaurantId"] = "2", ["OwnerId"] = "other" };
            using (var invalid = await IdentityRegistrationTests.PostAsync(client, "/MyRestaurant/Menu/Categories/Create", categoryFields))
            {
                Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
                Assert.Contains("bad-order", await invalid.Content.ReadAsStringAsync());
            }
            categoryFields["DisplayOrder"] = "3";
            using (var saved = await IdentityRegistrationTests.PostAsync(client, "/MyRestaurant/Menu/Categories/Create", categoryFields)) Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
            var current = (await service.GetMenuAsync("owner"))!;
            var category = current.Categories.Single(category => category.Name == "Супи");
            using (var duplicate = await IdentityRegistrationTests.PostAsync(client, "/MyRestaurant/Menu/Categories/Create", categoryFields))
            {
                Assert.Contains("A category with this name already exists", WebUtility.HtmlDecode(await duplicate.Content.ReadAsStringAsync()));
            }
            var editUrl = "/MyRestaurant/Menu/Dishes/1/Edit";
            var fields = DishFields();
            fields["RowVersion"] = Assert.Single(current.Categories.Single(category => category.Id == 1).Dishes).RowVersion;
            fields["Price"] = "2.501";
            using (var precision = await IdentityRegistrationTests.PostAsync(client, editUrl, fields))
            {
                Assert.Contains("at most two", WebUtility.HtmlDecode(await precision.Content.ReadAsStringAsync()));
            }
            fields["Price"] = "9.25"; fields["MenuCategoryId"] = category.Id.ToString();
            using (var edited = await IdentityRegistrationTests.PostAsync(client, editUrl, fields)) Assert.Equal(HttpStatusCode.Redirect, edited.StatusCode);
            var savedMenu = (await service.GetMenuAsync("owner"))!;
            var savedVersion = savedMenu.Categories.Single(item => item.Id == category.Id).Dishes.Single().RowVersion;
            using (var stale = await IdentityRegistrationTests.PostAsync(client, editUrl, fields))
            {
                // The same payload is already persisted: EF performs no UPDATE (approved no-op success).
                Assert.Equal(HttpStatusCode.Redirect, stale.StatusCode);
            }
            current = (await service.GetMenuAsync("owner"))!;
            Assert.Equal(savedVersion, current.Categories.Single(item => item.Id == category.Id).Dishes.Single().RowVersion);
            var emptyDelete = "/MyRestaurant/Menu/Categories/1/Delete";
            using (var removed = await IdentityRegistrationTests.PostAsync(client, emptyDelete, new Dictionary<string, string>())) Assert.Equal(HttpStatusCode.Redirect, removed.StatusCode);
            var dish = Assert.Single((await service.GetMenuAsync("owner"))!.Categories.Single(category => category.Id != 2).Dishes);
            using (var deleted = await IdentityRegistrationTests.PostAsync(client, "/MyRestaurant/Menu/Dishes/1/Delete", new Dictionary<string, string> { ["rowVersion"] = dish.RowVersion })) Assert.Equal(HttpStatusCode.Redirect, deleted.StatusCode);
            await using var db = database.Context();
            Assert.False(await db.Dishes.AnyAsync(item => item.Id == 1));
            Assert.True(await db.Dishes.AnyAsync(item => item.Id == 2));
            Assert.False(await db.MenuCategories.AnyAsync(item => item.Id == 1));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task DeleteDish_ConcurrentReferenceIsPreservedByForeignKey(bool orderReference)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            int referenceParent;
            await using (var db = database.Context())
            {
                if (orderReference)
                {
                    var order = new Order { CustomerId = "customer", RestaurantId = 1, OrderNumber = "concurrent-synthetic", CheckoutToken = Guid.NewGuid(), CheckoutRequestHash = new string('b', 64), Subtotal = 8.50m, TotalAmount = 8.50m, RestaurantNameSnapshot = "Original", PickupCitySnapshot = "София", PickupAddressSnapshot = "Synthetic", PickupPhoneSnapshot = "0000000" };
                    db.Orders.Add(order); await db.SaveChangesAsync(); referenceParent = order.Id;
                }
                else
                {
                    var cart = new Cart { UserId = "customer", RestaurantId = 1 };
                    db.Carts.Add(cart); await db.SaveChangesAsync(); referenceParent = cart.Id;
                }
            }
            var gate = new MenuDeletionGate();
            await using var intercepted = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
                services.AddDbContext<ApplicationDbContext>(options => options.AddInterceptors(gate))));
            await using var scope = intercepted.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            var dish = Assert.Single(Assert.Single((await service.GetMenuAsync("owner"))!.Categories).Dishes);
            var deleting = service.DeleteDishAsync("owner", dish.Id, dish.RowVersion);
            try
            {
                await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15));
                await using var writer = database.Context();
                await writer.Database.OpenConnectionAsync();
                await writer.Database.ExecuteSqlRawAsync("SET LOCK_TIMEOUT 1000");
                if (orderReference) writer.OrderItems.Add(new OrderItem { OrderId = referenceParent, DishId = dish.Id, DishName = "Concurrent snapshot", UnitPrice = 8.50m, Quantity = 1, LineTotal = 8.50m });
                else writer.CartItems.Add(new CartItem { CartId = referenceParent, DishId = dish.Id, Quantity = 1 });
                await writer.SaveChangesAsync();
            }
            finally
            {
                gate.Release.TrySetResult();
            }
            Assert.False((await deleting.WaitAsync(TimeSpan.FromSeconds(15))).Succeeded);
            await using var read = database.Context();
            Assert.True(await read.Dishes.AnyAsync(item => item.Id == dish.Id));
            Assert.Equal(orderReference ? 0 : 1, await read.CartItems.CountAsync());
            Assert.Equal(orderReference ? 1 : 0, await read.OrderItems.CountAsync());
            if (orderReference) Assert.Single(await read.Orders.ToListAsync());
            else Assert.Single(await read.Carts.ToListAsync());
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task HttpCreationNeedsNoVersion_ButEditingRequiresTheCurrentVersion(bool omitVersion)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            using var client = await LoginAsync(factory, "owner");
            var fields = DishFields();
            if (omitVersion)
            {
                fields.Remove("RowVersion");
            }
            using (var created = await IdentityRegistrationTests.PostAsync(client, "/MyRestaurant/Menu/Dishes/Create", fields))
            {
                Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
            }
            await using var read = database.Context();
            var dish = await read.Dishes.AsNoTracking().SingleAsync(dish => dish.Name == "Safe submitted name");
            var version = Convert.ToBase64String(dish.RowVersion);
            var editUrl = "/MyRestaurant/Menu/Dishes/" + dish.Id + "/Edit";
            fields["Name"] = "Changed with a version";
            using (var missing = await IdentityRegistrationTests.PostAsync(client, editUrl, fields))
            {
                Assert.Equal(HttpStatusCode.OK, missing.StatusCode);
                Assert.Contains("The data has changed", WebUtility.HtmlDecode(await missing.Content.ReadAsStringAsync()));
            }
            var unchanged = await read.Dishes.AsNoTracking().SingleAsync(item => item.Id == dish.Id);
            Assert.Equal("Safe submitted name", unchanged.Name);
            Assert.Equal(version, Convert.ToBase64String(unchanged.RowVersion));
            fields["RowVersion"] = version;
            using (var edited = await IdentityRegistrationTests.PostAsync(client, editUrl, fields))
            {
                Assert.Equal(HttpStatusCode.Redirect, edited.StatusCode);
            }
            var updated = await read.Dishes.AsNoTracking().SingleAsync(item => item.Id == dish.Id);
            Assert.Equal("Changed with a version", updated.Name);
            Assert.NotEqual(version, Convert.ToBase64String(updated.RowVersion));
        }

        [Fact]
        public async Task FailedCategorySave_ReadsPersistedStateAndAllowsRetryInAFreshScope()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            var parentVersion = await RestaurantVersionAsync(database);
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            await using (var db = database.Context())
            {
                // Failure injection affects only this disposable test database.
                await db.Database.ExecuteSqlRawAsync(
                    "CREATE TRIGGER [SyntheticCategoryFailure] ON [MenuCategory] AFTER INSERT AS THROW 51099, 'Synthetic failure', 1;");
            }

            var result = await service.CreateCategoryAsync("owner",
                new MenuCategoryInputDto { Name = "Retry category" });

            Assert.False(result.Succeeded);
            Assert.DoesNotContain("51099", result.Error!);
            Assert.DoesNotContain("SQL", result.Error!);
            Assert.Contains("Changes were not saved", result.Error!);
            var unchanged = (await service.GetMenuAsync("owner"))!;
            Assert.Equal(parentVersion, await RestaurantVersionAsync(database));
            Assert.DoesNotContain(unchanged.Categories, category => category.Name == "Retry category");

            await using (var db = database.Context())
            {
                await db.Database.ExecuteSqlRawAsync("DROP TRIGGER [SyntheticCategoryFailure]");
            }
            await using var retryScope = factory.Services.CreateAsyncScope();
            var retryService = retryScope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            var retried = await retryService.CreateCategoryAsync("owner",
                new MenuCategoryInputDto { Name = "Retry category" });

            Assert.True(retried.Succeeded);
            var saved = (await service.GetMenuAsync("owner"))!;
            Assert.Single(saved.Categories, category => category.Name == "Retry category");
            Assert.Equal(parentVersion, await RestaurantVersionAsync(database));
        }


        [Fact]
        public async Task InvalidDishVersions_AreRejectedIncludingIdenticalEdits()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            var dish = Assert.Single(Assert.Single((await service.GetMenuAsync("owner"))!.Categories).Dishes);
            var input = new DishInputDto
            {
                MenuCategoryId = dish.MenuCategoryId,
                Name = dish.Name,
                Description = dish.Description,
                PortionText = dish.PortionText,
                Price = dish.Price,
                ImageUrl = dish.ImageUrl,
                DisplayOrder = dish.DisplayOrder,
                IsActive = dish.IsActive,
                IsAvailable = dish.IsAvailable
            };
            foreach (var version in new[] { null, "", " ", "%%%", "AA==", "AAAAAAAAAA==", "AAAAAAAAAAAA" })
            {
                Assert.False((await MutateAsync(factory, command => command.EditDishAsync("owner", dish.Id, version!, input))).Succeeded);
                Assert.False((await MutateAsync(factory, command => command.DeleteDishAsync("owner", dish.Id, version!))).Succeeded);
                Assert.False((await MutateAsync(factory, command => command.DeactivateDishAsync("owner", dish.Id, version!))).Succeeded);
            }
            var current = Assert.Single(Assert.Single((await service.GetMenuAsync("owner"))!.Categories).Dishes);
            Assert.Equal(dish.RowVersion, current.RowVersion);
            Assert.Equal(dish.Name, current.Name);
            Assert.Equal(dish.IsActive, current.IsActive);
        }

        [Fact]
        public async Task FailedDishSave_SubsequentReadInSameScopeReturnsPersistedValues()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await SetupAsync(database, factory);
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();
            var original = Assert.Single(Assert.Single((await service.GetMenuAsync("owner"))!.Categories).Dishes);
            await using (var db = database.Context())
            {
                await db.Database.ExecuteSqlRawAsync(
                    "CREATE TRIGGER [SyntheticDishFailure] ON [Dish] AFTER UPDATE AS THROW 51099, 'Synthetic failure', 1;");
            }
            var result = await service.EditDishAsync("owner", original.Id, original.RowVersion, Input(name: "Unsaved dish"));
            Assert.False(result.Succeeded);
            var current = Assert.Single(Assert.Single((await service.GetMenuAsync("owner"))!.Categories).Dishes);
            Assert.Equal(original.Name, current.Name);
            Assert.Equal(original.Price, current.Price);
            Assert.Equal(original.IsActive, current.IsActive);
            Assert.Equal(original.RowVersion, current.RowVersion);
        }

        private static async Task<byte[]> RestaurantVersionAsync(SqlTestDatabase database)
        {
            await using var db = database.Context();
            return await db.Restaurants.Where(restaurant => restaurant.Id == 1)
                .Select(restaurant => restaurant.RowVersion).SingleAsync();
        }

        private static async Task<RestaurantOperationResultDto> MutateAsync(
            TestApplicationFactory factory,
            Func<IRestaurantMenuService, Task<RestaurantOperationResultDto>> command)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            return await command(scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>());
        }

        private static DishInputDto Input(string name = "Valid dish", string description = "Synthetic ingredients and allergens", string portion = "350 г", decimal price = 2.50m, string? image = null, int category = 1)
        {
            return new DishInputDto { MenuCategoryId = category, Name = name, Description = description, PortionText = portion, Price = price, ImageUrl = image };
        }

        private static Dictionary<string, string> DishFields()
        {
            return new Dictionary<string, string> { ["RowVersion"] = "", ["MenuCategoryId"] = "1", ["Name"] = "Safe submitted name", ["Description"] = "Safe ingredients and allergens", ["PortionText"] = "350 г", ["Price"] = "2.50", ["DisplayOrder"] = "0", ["IsActive"] = "true", ["IsAvailable"] = "false" };
        }

        private static async Task<RestaurantOperationResultDto> CreateCategoryAsync(TestApplicationFactory factory, string name)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>().CreateCategoryAsync("owner", new MenuCategoryInputDto { Name = name });
        }

        private static async Task<RestaurantOperationResultDto> EditDishAsync(TestApplicationFactory factory, int id, string version, string name)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>().EditDishAsync("owner", id, version, Input(name: name));
        }

        private static async Task<HttpClient> LoginAsync(TestApplicationFactory factory, string id)
        {
            var client = IdentityRegistrationTests.Client(factory);
            using var response = await IdentityRegistrationTests.PostAsync(client, "/Identity/Account/Login", new Dictionary<string, string> { ["Input.Email"] = id + "@example.invalid", ["Input.Password"] = "Abcdefg1" });
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            return client;
        }

        private static async Task SetupAsync(SqlTestDatabase database, TestApplicationFactory factory)
        {
            await IdentityRegistrationTests.ProvisionRolesAsync(database);
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                foreach (var id in new[] { "owner", "other", "customer", "admin", "courier" })
                {
                    var user = new ApplicationUser { Id = id, UserName = id + "@example.invalid", Email = id + "@example.invalid", FirstName = "Synthetic", LastName = "Account" };
                    Assert.True((await users.CreateAsync(user, "Abcdefg1")).Succeeded);
                    var roles = id == "admin" ? new[] { RoleNames.Admin } : id == "courier" ? new[] { RoleNames.Customer, RoleNames.Courier }
                        : id == "owner" || id == "other" ? new[] { RoleNames.Customer, RoleNames.Restaurant } : new[] { RoleNames.Customer };
                    Assert.True((await users.AddToRolesAsync(user, roles)).Succeeded);
                }
            }
            await using var db = database.Context();
            var area = new DeliveryArea { Name = "Synthetic district", NormalizedName = "SYNTHETIC DISTRICT" }; db.DeliveryAreas.Add(area);
            foreach (var id in new[] { "owner", "other" })
            {
                var restaurant = new Restaurant { OwnerId = id, Name = "Synthetic " + id, Slug = "synthetic-" + id, Description = "Synthetic restaurant description", Address = "Synthetic address", PhoneNumber = "0000000", DeliveryArea = area, DeliveryFee = 2.5m, ApprovalStatus = ApprovalStatus.Approved };
                var category = new MenuCategory { Restaurant = restaurant, Name = id == "owner" ? "Основни" : "Foreign category", NormalizedName = id == "owner" ? "ОСНОВНИ" : "FOREIGN CATEGORY" };
                db.Dishes.Add(new Dish { MenuCategory = category, Name = id == "owner" ? "Legacy dish" : "Foreign dish", Description = "Synthetic description", PortionText = "350 г", Price = 8.50m, IsActive = false, ImagePath = "invalid-legacy-url" });
            }
            await db.SaveChangesAsync();
        }
    }
}
