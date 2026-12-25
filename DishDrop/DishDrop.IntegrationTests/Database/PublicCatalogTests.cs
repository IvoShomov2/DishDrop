using System.Net;
using System.Text.RegularExpressions;
using DishDrop.Core.Services.Catalog;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class PublicCatalogTests
    {
        [Fact]
        public async Task AnonymousJourney_StoresOnlyTemporarySession_EncodesInputAndKeepsAddressOutOfUrls()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            var clock = new CatalogTestClock();
            await using var host = ClockHost(factory, clock);
            using var client = IdentityRegistrationTests.Client(host);
            using var home = await client.GetAsync("/");
            Assert.Equal(HttpStatusCode.OK, home.StatusCode);
            var homeHtml = WebUtility.HtmlDecode(await home.Content.ReadAsStringAsync());
            Assert.Contains("Great food.", homeHtml); Assert.Contains("How DishDrop works", homeHtml); Assert.Contains("Coming soon", homeHtml);
            var address = "Синтетична <script>alert(1)</script> 12";
            using var selected = await SelectAsync(client, address, "1");
            Assert.Equal(HttpStatusCode.Redirect, selected.StatusCode);
            Assert.Equal("/Restaurants", selected.Headers.Location!.ToString());
            var cookie = selected.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith(".DishDrop.Browsing="));
            Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Синтетична", cookie);
            using var listing = await client.GetAsync("/Restaurants");
            Assert.Equal(HttpStatusCode.OK, listing.StatusCode);
            Assert.Contains("no-store", listing.Headers.CacheControl!.ToString());
            var html = await listing.Content.ReadAsStringAsync();
            Assert.Contains("&lt;script&gt;", html); Assert.DoesNotContain("<script>alert(1)</script>", html);
            Assert.Contains(address, WebUtility.HtmlDecode(html));
            foreach (Match link in Regex.Matches(html, "(?:href|action|src)=\"([^\"]+)\""))
            {
                Assert.DoesNotContain(address, WebUtility.HtmlDecode(link.Groups[1].Value));
            }
            using var menu = await client.GetAsync("/Restaurants/1");
            Assert.Equal(HttpStatusCode.OK, menu.StatusCode);
            var menuHtml = await menu.Content.ReadAsStringAsync();
            Assert.DoesNotContain("<script>bad()</script>", menuHtml);
            Assert.Contains("Съдържа мляко", WebUtility.HtmlDecode(menuHtml));
            Assert.Contains("Temporarily unavailable", WebUtility.HtmlDecode(menuHtml));
            Assert.DoesNotContain("Add to cart", WebUtility.HtmlDecode(menuHtml));
            Assert.DoesNotMatch(@"<script\b[^>]*\bsrc=""[^""]*jquery\.validate", menuHtml);
            await using var read = database.Context();
            Assert.Empty(await read.CustomerAddresses.ToListAsync()); Assert.Empty(await read.Carts.ToListAsync()); Assert.Empty(await read.Orders.ToListAsync());
        }

        [Fact]
        public async Task LocationValidation_RejectsBadAddressesAndDistricts_PreservesSafeInputAndRequiresAntiforgery()
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            using (var csrf = await client.PostAsync("/Restaurants/Location", new FormUrlEncodedContent(new Dictionary<string, string>()))) Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            foreach (var address in new[] { "", "    ", "  ab  ", new string('a', 201) })
            {
                using var response = await SelectAsync(client, address, "1");
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Contains("validation-summary-errors", await response.Content.ReadAsStringAsync());
                using var noContext = await client.GetAsync("/Restaurants");
                Assert.Equal("/Restaurants/Location", noContext.Headers.Location!.ToString());
            }
            foreach (var district in new[] { "", "0", "99999", "3", "malformed" })
            {
                using var response = await SelectAsync(client, "Safe synthetic street 12", district);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var html = await response.Content.ReadAsStringAsync();
                Assert.Contains("Safe synthetic street 12", html); Assert.Contains("validation-summary-errors", html);
            }
            using (var valid = await SelectAsync(client, "  abc 5  ", "1")) Assert.Equal(HttpStatusCode.Redirect, valid.StatusCode);
            Assert.Contains("abc 5", await client.GetStringAsync("/Restaurants"));
            await using var db = database.Context(); Assert.Empty(await db.CustomerAddresses.ToListAsync());
        }

        [Fact]
        public async Task SessionIsolation_ChangeAndRealSlidingExpiry_RevalidateDistrictWithoutSavingAddresses()
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            var clock = new CatalogTestClock(); await using var host = ClockHost(factory, clock);
            using var first = IdentityRegistrationTests.Client(host); using var second = IdentityRegistrationTests.Client(host);
            using (var missing = await second.GetAsync("/Restaurants/1")) Assert.Equal("/Restaurants/Location", missing.Headers.Location!.ToString());
            using (var selected = await SelectAsync(first, "First synthetic street 12", "1")) Assert.Equal(HttpStatusCode.Redirect, selected.StatusCode);
            using (var isolated = await second.GetAsync("/Restaurants")) Assert.Equal(HttpStatusCode.Redirect, isolated.StatusCode);
            Assert.DoesNotContain("previous selection", WebUtility.HtmlDecode(await second.GetStringAsync("/Restaurants/Location")));
            using (var selected = await SelectAsync(second, "Second synthetic street 22", "2")) Assert.Equal(HttpStatusCode.Redirect, selected.StatusCode);
            Assert.DoesNotContain("Second synthetic", await first.GetStringAsync("/Restaurants"));
            Assert.DoesNotContain("First synthetic", await second.GetStringAsync("/Restaurants"));
            using (var changed = await SelectAsync(first, "Changed synthetic street 33", "2")) Assert.Equal(HttpStatusCode.Redirect, changed.StatusCode);
            Assert.Contains("Changed synthetic street 33", await first.GetStringAsync("/Restaurants"));
            var options = host.Services.GetRequiredService<IOptions<SessionOptions>>().Value;
            Assert.Equal(TimeSpan.FromMinutes(30), options.IdleTimeout); Assert.True(options.Cookie.HttpOnly);
            Assert.Equal(SameSiteMode.Lax, options.Cookie.SameSite); Assert.False(options.Cookie.IsEssential);
            clock.UtcNow += TimeSpan.FromMinutes(29);
            using (var alive = await first.GetAsync("/Restaurants")) Assert.Equal(HttpStatusCode.OK, alive.StatusCode);
            clock.UtcNow += TimeSpan.FromMinutes(29);
            using (var refreshed = await first.GetAsync("/Restaurants")) Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
            clock.UtcNow += TimeSpan.FromMinutes(31);
            using (var expired = await first.GetAsync("/Restaurants")) Assert.Equal("/Restaurants/Location", expired.Headers.Location!.ToString());
            var expiredPage = WebUtility.HtmlDecode(await first.GetStringAsync("/Restaurants/Location"));
            Assert.Contains("Choose your delivery address", expiredPage);
            Assert.DoesNotContain("previous selection", expiredPage);
            Assert.DoesNotContain("Changed synthetic street 33", expiredPage);
            using (var selected = await SelectAsync(first, "Active synthetic street 44", "1")) Assert.Equal(HttpStatusCode.Redirect, selected.StatusCode);
            await using (var db = database.Context()) { (await db.DeliveryAreas.SingleAsync(area => area.Id == 1)).IsActive = false; await db.SaveChangesAsync(); }
            using (var invalidated = await first.GetAsync("/Restaurants/1")) Assert.Equal("/Restaurants/Location", invalidated.Headers.Location!.ToString());
            Assert.Contains("Your selected district is no longer active", WebUtility.HtmlDecode(await first.GetStringAsync("/Restaurants/Location")));
            await using var read = database.Context(); Assert.Empty(await read.CustomerAddresses.ToListAsync());
        }

        [Fact]
        public async Task CatalogVisibility_UsesCoverageNotPhysicalDistrict_AndRechecksDirectRequests()
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var host = ClockHost(factory, new CatalogTestClock());
            await using var scope = host.Services.CreateAsyncScope(); var service = scope.ServiceProvider.GetRequiredService<IPublicCatalogService>();
            var list = await service.GetRestaurantsAsync(1, null);
            Assert.Equal(new[] { 1, 10, 7, 9, 8 }, list.Select(item => item.Id));
            Assert.Contains(list, item => item.Id == 1); Assert.DoesNotContain(list, item => item.Id == 2);
            Assert.Equal("Closed", list.Single(item => item.Id == 7).AvailabilityText);
            Assert.Equal("Today: day off", list.Single(item => item.Id == 8).TodayHours);
            Assert.Equal("Temporarily paused", list.Single(item => item.Id == 9).AvailabilityText);
            Assert.Empty(await service.GetRestaurantsAsync(3, null)); Assert.Empty(await service.GetRestaurantsAsync(4, null));
            using var client = IdentityRegistrationTests.Client(host);
            using var selected = await SelectAsync(client, "Synthetic street 12", "1");
            foreach (var id in new[] { 2, 3, 4, 5, 6, 11, 99999 })
            {
                Assert.Null(await service.GetMenuAsync(id, 1));
                using var denied = await client.GetAsync("/Restaurants/" + id);
                Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
                Assert.DoesNotContain("Restricted description", await denied.Content.ReadAsStringAsync());
            }
            foreach (var id in new[] { 7, 8, 9 }) { using var browse = await client.GetAsync("/Restaurants/" + id); Assert.Equal(HttpStatusCode.OK, browse.StatusCode); }
            await using (var db = database.Context()) { (await db.Restaurants.SingleAsync(item => item.Id == 1)).IsActive = false; await db.SaveChangesAsync(); }
            using var suspended = await client.GetAsync("/Restaurants/1"); Assert.Equal(HttpStatusCode.NotFound, suspended.StatusCode);
        }

        [Theory]
        [InlineData(2026, 12, 14, 7, 59, false)]
        [InlineData(2026, 12, 14, 8, 0, true)]
        [InlineData(2026, 12, 14, 19, 59, true)]
        [InlineData(2026, 12, 14, 20, 0, false)]
        [InlineData(2026, 12, 13, 22, 0, false)]
        [InlineData(2026, 7, 13, 6, 59, false)]
        [InlineData(2026, 7, 13, 7, 0, true)]
        [InlineData(2026, 7, 13, 19, 0, false)]
        [InlineData(2026, 7, 12, 21, 0, false)]
        public async Task SofiaClock_OpeningInclusiveClosingExclusive_AndDaylightSaving(int year, int month, int day, int hour, int minute, bool open)
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            var clock = new CatalogTestClock { UtcNow = new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.Zero) };
            await using var host = ClockHost(factory, clock); await using var scope = host.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IPublicCatalogService>();
            var restaurant = (await service.GetMenuAsync(1, 1))!.Restaurant;
            Assert.Equal(open, restaurant.IsOpen); Assert.Equal(open ? "Open" : "Closed", restaurant.AvailabilityText);
            Assert.Equal("Today: 10:00 – 22:00", restaurant.TodayHours);
        }

        [Fact]
        public async Task SearchAndActiveMenu_AreOrderedEncodedAndHonestAboutEmptyResults()
        {
            await using var database = await SqlTestDatabase.CreateAsync(); await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var host = ClockHost(factory, new CatalogTestClock()); await using var scope = host.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IPublicCatalogService>();
            Assert.Equal(1, Assert.Single(await service.GetRestaurantsAsync(1, "  Аромат  ")).Id);
            Assert.Empty(await service.GetRestaurantsAsync(1, "Not present"));
            var menu = (await service.GetMenuAsync(1, 1))!;
            Assert.Equal(new[] { "Салати", "Основни", "Предястия" }, menu.Categories.Select(category => category.Name));
            var main = menu.Categories.Single(category => category.Name == "Основни");
            Assert.Equal(new[] { "А dish", "Б dish", "Ястие <script>bad()</script>" }, main.Dishes.Select(dish => dish.Name));
            Assert.False(main.Dishes.Last().IsAvailable); Assert.Equal(9.50m, main.Dishes.Last().Price); Assert.Equal("350 г", main.Dishes.Last().PortionText);
            Assert.Null(main.Dishes.Last().ImageUrl); Assert.DoesNotContain(menu.Categories, category => category.Name == "Hidden category");
            Assert.DoesNotContain(main.Dishes, dish => dish.Name == "Inactive dish");
            using var client = IdentityRegistrationTests.Client(host); using var selected = await SelectAsync(client, "Search synthetic street 12", "1");
            var escaped = await client.GetStringAsync("/Restaurants?search=" + Uri.EscapeDataString("<script>query()</script>"));
            Assert.DoesNotContain("<script>query()</script>", escaped); Assert.Contains("No matches", WebUtility.HtmlDecode(escaped));
            var emptyMenu = WebUtility.HtmlDecode(await client.GetStringAsync("/Restaurants/10")); Assert.Contains("Menu coming soon", emptyMenu);
            using var changed = await SelectAsync(client, "Empty synthetic street 12", "4");
            Assert.Contains("No restaurants", WebUtility.HtmlDecode(await client.GetStringAsync("/Restaurants")));
        }

        [Fact]
        public async Task MissingReferenceDistricts_ShowAnHonestStateWithoutInventedChoices()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            using var client = IdentityRegistrationTests.Client(factory);
            var html = WebUtility.HtmlDecode(await client.GetStringAsync("/Restaurants/Location"));
            Assert.Contains("no available districts", html);
            Assert.DoesNotContain("Средец", html);
            using var rejected = await SelectAsync(client, "Synthetic street 12", "1");
            Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
            Assert.Contains("validation-summary-errors", await rejected.Content.ReadAsStringAsync());
        }

        private static WebApplicationFactory<DishDrop.Web.Program> ClockHost(TestApplicationFactory factory, CatalogTestClock clock)
        {
            return factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<IPublicCatalogService>();
                services.AddScoped<IPublicCatalogService>(provider => new PublicCatalogService(
                    provider.GetRequiredService<ApplicationDbContext>(), clock.UtcNow));
                services.Configure<MemoryDistributedCacheOptions>(options => options.Clock = clock);
            }));
        }

        private static Task<HttpResponseMessage> SelectAsync(HttpClient client, string street, string district)
        {
            return IdentityRegistrationTests.PostAsync(client, "/Restaurants/Location", new Dictionary<string, string> { ["StreetAddress"] = street, ["DistrictId"] = district });
        }

        private static async Task SetupAsync(SqlTestDatabase database)
        {
            await using var db = database.Context();
            db.DeliveryAreas.AddRange(new DeliveryArea { Name = "Средец", NormalizedName = "СРЕДЕЦ" }, new DeliveryArea { Name = "Лозенец", NormalizedName = "ЛОЗЕНЕЦ" }, new DeliveryArea { Name = "Изгрев", NormalizedName = "ИЗГРЕВ", IsActive = false }, new DeliveryArea { Name = "Витоша", NormalizedName = "ВИТОША" });
            await db.SaveChangesAsync();
            var names = new[] { "Аромат & кухня", "Физически в Средец", "Suspended", "Pending", "Rejected", "Inactive coverage", "Затворена кухня", "Почивна кухня", "Пауза кухня", "Без меню", "Inactive district" };
            for (var i = 1; i <= names.Length; i++)
            {
                var owner = new ApplicationUser { Id = "catalog-owner-" + i, UserName = "synthetic" + i + "@example.invalid", Email = "synthetic" + i + "@example.invalid", NormalizedUserName = "SYNTHETIC" + i + "@EXAMPLE.INVALID", NormalizedEmail = "SYNTHETIC" + i + "@EXAMPLE.INVALID", FirstName = "Synthetic", LastName = "Owner" };
                var restaurant = new Restaurant { Owner = owner, Name = names[i-1], Slug = "catalog-synthetic-" + i, Description = i >= 3 && i <= 6 ? "Restricted description" : "Synthetic restaurant description", Address = "Synthetic business address", PhoneNumber = "0000000", DeliveryAreaId = i == 2 ? 1 : 2, DeliveryFee = 2.50m, ApprovalStatus = i == 4 ? ApprovalStatus.Pending : i == 5 ? ApprovalStatus.Rejected : ApprovalStatus.Approved, IsActive = i != 3, IsAcceptingOrders = i != 9, ImagePath = "invalid-image-url" };
                db.Restaurants.Add(restaurant); await db.SaveChangesAsync();
                db.RestaurantDeliveryAreas.Add(new RestaurantDeliveryArea { RestaurantId = restaurant.Id, DeliveryAreaId = i == 2 ? 2 : i == 11 ? 3 : 1, IsActive = i != 6 });
                db.RestaurantWorkingPeriods.Add(new RestaurantWorkingPeriod { RestaurantId = restaurant.Id, DayOfWeek = i == 8 ? DayOfWeek.Tuesday : DayOfWeek.Monday, OpensAt = i == 7 ? new TimeOnly(8,0) : new TimeOnly(10,0), ClosesAt = i == 7 ? new TimeOnly(9,0) : new TimeOnly(22,0) });
            }
            var salads = new MenuCategory { RestaurantId = 1, Name = "Салати", NormalizedName = "САЛАТИ", DisplayOrder = 1 };
            var main = new MenuCategory { RestaurantId = 1, Name = "Основни", NormalizedName = "ОСНОВНИ", DisplayOrder = 2 };
            var hidden = new MenuCategory { RestaurantId = 1, Name = "Hidden category", NormalizedName = "HIDDEN CATEGORY", IsActive = false };
            db.MenuCategories.AddRange(salads, main, hidden, new MenuCategory { RestaurantId = 1, Name = "Предястия", NormalizedName = "ПРЕДЯСТИЯ", DisplayOrder = 3 });
            db.Dishes.AddRange(
                new Dish { MenuCategory = salads, Name = "Салата", Description = "Synthetic salad description", PortionText = "250 г", Price = 4.50m },
                new Dish { MenuCategory = main, Name = "Ястие <script>bad()</script>", Description = "Съдържа мляко и ядки.", PortionText = "350 г", Price = 9.50m, IsAvailable = false, DisplayOrder = 2, ImagePath = "javascript:bad()" },
                new Dish { MenuCategory = main, Name = "Б dish", Description = "Synthetic dish description", PortionText = "250 г", Price = 4.50m, DisplayOrder = 1 },
                new Dish { MenuCategory = main, Name = "А dish", Description = "Synthetic dish description", PortionText = "250 г", Price = 4.50m, DisplayOrder = 1 },
                new Dish { MenuCategory = main, Name = "Inactive dish", Description = "Synthetic dish description", PortionText = "250 г", Price = 4.50m, IsActive = false },
                new Dish { MenuCategory = hidden, Name = "Hidden dish", Description = "Synthetic dish description", PortionText = "250 г", Price = 4.50m });
            await db.SaveChangesAsync();
        }
    }
}
