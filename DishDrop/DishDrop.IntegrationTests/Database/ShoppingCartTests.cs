using System.Net;
using System.Text.RegularExpressions;
using DishDrop.Core.Services.Cart;
using DishDrop.Core.Services.Catalog;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection.Extensions;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class ShoppingCartTests
    {
        [Fact]
        public async Task HeaderNavigation_IsCompactAndPreservesRoleAppropriateAccess()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using (var db = database.Context())
            {
                db.Set<RestaurantApprovalHistory>().Add(new RestaurantApprovalHistory
                {
                    RestaurantId = 1,
                    FromStatus = ApprovalStatus.Pending,
                    ToStatus = ApprovalStatus.Approved,
                    ChangedByUserId = "admin",
                    ChangedAtUtc = DateTime.UtcNow,
                    Reason = "Synthetic approval evidence"
                });
                await db.SaveChangesAsync();
            }
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var host = CreateClockHost(factory);
            using var customer = IdentityRegistrationTests.Client(host);
            using var owner = IdentityRegistrationTests.Client(host);
            using var admin = IdentityRegistrationTests.Client(host);
            using var courier = IdentityRegistrationTests.Client(host);

            var guestHeader = Header(await customer.GetStringAsync("/"));
            Assert.Contains("Create account", guestHeader);
            Assert.Contains("Sign in", guestHeader);
            Assert.DoesNotContain("header-account", guestHeader);

            await LoginAsync(customer, "buyer");
            var customerHeader = Header(await customer.GetStringAsync("/"));
            Assert.Contains("Restaurant application", customerHeader);
            Assert.Contains("aria-label=\"Shopping cart, 0 items\"", customerHeader);
            Assert.Contains("<details class=\"header-account\"", customerHeader);
            Assert.Contains("My profile", customerHeader);
            Assert.Contains("My orders", customerHeader);
            Assert.Contains("My addresses", customerHeader);
            Assert.Contains("Sign out", customerHeader);
            Assert.Contains("method=\"post\"", customerHeader);
            Assert.Contains("__RequestVerificationToken", customerHeader);

            await LoginAsync(owner, "owner1");
            var ownerHeader = Header(await owner.GetStringAsync("/"));
            Assert.Contains("My restaurant", ownerHeader);
            Assert.DoesNotContain("Restaurant application", ownerHeader);
            Assert.DoesNotContain("/MyRestaurant/Menu", ownerHeader);
            Assert.DoesNotContain("/MyRestaurant/Orders", ownerHeader);
            Assert.Contains("Shopping cart, 0 items", ownerHeader);
            var management = await owner.GetStringAsync("/MyRestaurant");
            Assert.Contains("/MyRestaurant/Menu", management);
            Assert.Contains("/MyRestaurant/Orders", management);
            Assert.Contains("Application history", management);
            var applicationHistory = await owner.GetStringAsync("/RestaurantApplications");
            Assert.Contains("Status: Approved", applicationHistory);
            Assert.Contains("Synthetic approval evidence", applicationHistory);

            await LoginAsync(admin, "admin");
            var adminHeader = Header(await admin.GetStringAsync("/"));
            Assert.Contains("href=\"/Admin", adminHeader);
            Assert.Contains("Restaurant applications", adminHeader);
            Assert.DoesNotContain("Shopping cart", adminHeader);
            Assert.DoesNotContain("My orders", adminHeader);
            Assert.DoesNotContain("My addresses", adminHeader);
            Assert.DoesNotContain("My restaurant", adminHeader);
            Assert.Contains("Sign out", adminHeader);

            await LoginAsync(courier, "courier");
            var courierHeader = Header(await courier.GetStringAsync("/"));
            Assert.Contains("Shopping cart, 0 items", courierHeader);
            Assert.Contains("My orders", courierHeader);
            Assert.DoesNotContain("Restaurant application", courierHeader);
            Assert.DoesNotContain("My restaurant", courierHeader);

            await using (var db = database.Context())
            {
                (await db.Users.FindAsync("owner1"))!.IsBlockPending = true;
                await db.SaveChangesAsync();
            }
            var pendingHeader = Header(await owner.GetStringAsync("/"));
            Assert.Contains("/MyRestaurant/Orders", pendingHeader);
            Assert.Contains("My restaurant", pendingHeader);
            Assert.DoesNotContain("Shopping cart", pendingHeader);
            Assert.DoesNotContain("My orders", pendingHeader);
            Assert.DoesNotContain("My addresses", pendingHeader);
            Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync("/MyRestaurant/Orders")).StatusCode);
        }

        private static string Header(string html)
        {
            return Regex.Match(html, "<header\\b[^>]*class=\"site-header\"[^>]*>[\\s\\S]*?</header>").Value;
        }

        [Fact]
        public async Task RestaurantOrders_SequentialTransitionsAndRestrictedCompletion()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var host = CreateClockHost(factory);
            using var customer = IdentityRegistrationTests.Client(host);
            using var owner = IdentityRegistrationTests.Client(host);
            using var foreign = IdentityRegistrationTests.Client(host);
            using var anonymous = await owner.GetAsync("/MyRestaurant/Orders");
            Assert.Equal(HttpStatusCode.Redirect, anonymous.StatusCode);

            await LoginAsync(customer, "buyer");
            await LoginAsync(owner, "owner1");
            await LoginAsync(foreign, "owner2");
            var id = await PlaceRestaurantOrderAsync(customer, database);
            var path = "/MyRestaurant/Orders/" + id;
            using var customerDenied = await customer.GetAsync("/MyRestaurant/Orders");
            Assert.Equal(HttpStatusCode.Redirect, customerDenied.StatusCode);
            using var foreignDenied = await foreign.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, foreignDenied.StatusCode);

            await using (var db = database.Context())
            {
                (await db.Dishes.FindAsync(1))!.Price = 99m;
                (await db.Dishes.FindAsync(1))!.Name = "Changed name";
                await db.SaveChangesAsync();
            }
            var list = await owner.GetStringAsync("/MyRestaurant/Orders");
            Assert.Contains("New orders", list);
            Assert.Contains(path, list);
            Assert.DoesNotContain(path, await foreign.GetStringAsync("/MyRestaurant/Orders"));
            var details = await owner.GetStringAsync(path);
            Assert.Contains("Dish 1", details);
            Assert.Contains("6,25 EUR", details);
            Assert.Contains("8,75 EUR", details);
            Assert.Contains("Please ring", details);
            Assert.DoesNotContain("Changed name", details);
            var fields = await OwnerOrderFieldsAsync(owner, path);
            var foreignFields = new Dictionary<string, string>(fields)
            {
                ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(foreign, "/MyRestaurant/Orders")
            };
            using var unauthorized = await foreign.PostAsync(path + "/Accept", new FormUrlEncodedContent(foreignFields));
            using var csrf = await owner.PostAsync(path + "/Accept", new FormUrlEncodedContent(Array.Empty<KeyValuePair<string, string>>()));
            Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            await PostOwnerOrderAsync(owner, path + "/Ready", fields);
            await using (var db = database.Context())
            {
                Assert.Equal(OrderStatus.New, (await db.Orders.SingleAsync()).Status);
                (await db.Restaurants.FindAsync(1))!.IsActive = false;
                await db.SaveChangesAsync();
            }
            await PostOwnerOrderAsync(owner, path + "/Accept", fields);
            await using (var db = database.Context())
            {
                Assert.Equal(OrderStatus.New, (await db.Orders.SingleAsync()).Status);
                (await db.Restaurants.FindAsync(1))!.IsActive = true;
                await db.SaveChangesAsync();
            }
            var responses = await Task.WhenAll(owner.PostAsync(path + "/Accept", new FormUrlEncodedContent(fields)),
                owner.PostAsync(path + "/Accept", new FormUrlEncodedContent(fields)));
            foreach (var response in responses)
            {
                using (response)
                {
                    Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
                }
            }
            Assert.Contains("Accepted", await customer.GetStringAsync("/CustomerOrders/Details/" + id));
            await using (var db = database.Context())
            {
                Assert.Equal(OrderStatus.Accepted, (await db.Orders.SingleAsync()).Status);
                Assert.Single(await db.Set<OrderStatusHistory>().Where(h => h.ToStatus == OrderStatus.Accepted).ToListAsync());
                (await db.Restaurants.FindAsync(1))!.IsActive = false;
                await db.SaveChangesAsync();
            }
            fields = await OwnerOrderFieldsAsync(owner, path);
            await PostOwnerOrderAsync(owner, path + "/Prepare", fields);
            await using (var db = database.Context())
            {
                Assert.Equal(OrderStatus.Preparing, (await db.Orders.SingleAsync()).Status);
                (await db.Users.FindAsync("owner1"))!.IsBlockPending = true;
                await db.SaveChangesAsync();
            }
            fields = await OwnerOrderFieldsAsync(owner, path);
            Assert.DoesNotContain("Order history", await owner.GetStringAsync("/MyRestaurant/Orders"));
            await PostOwnerOrderAsync(owner, path + "/Ready", fields);
            await using (var db = database.Context())
            {
                var history = await db.Set<OrderStatusHistory>().OrderBy(h => h.Id).ToListAsync();
                Assert.Equal(new[] { OrderStatus.New, OrderStatus.Accepted, OrderStatus.Preparing, OrderStatus.Ready }, history.Select(h => h.ToStatus));
                Assert.All(history.Skip(1), h => Assert.Equal("owner1", h.ChangedByUserId));
                Assert.Equal(OrderStatus.Ready, (await db.Orders.SingleAsync()).Status);
                Assert.Equal(PaymentStatus.Pending, (await db.Payments.SingleAsync()).Status);
                Assert.Equal(DeliveryStatus.AwaitingCourier, (await db.Deliveries.SingleAsync()).Status);
                (await db.Users.FindAsync("owner1"))!.IsActive = false;
                await db.SaveChangesAsync();
            }
            Assert.Contains("Ready for pickup", await customer.GetStringAsync("/CustomerOrders/Details/" + id));
            using var inactive = await owner.GetAsync("/MyRestaurant/Orders");
            Assert.Equal(HttpStatusCode.Redirect, inactive.StatusCode);
        }

        [Theory]
        [InlineData("success")]
        [InlineData("rollback")]
        [InlineData("paid")]
        [InlineData("pending-block")]
        public async Task RestaurantOrders_RejectionIsAtomicAndRequiresEligibility(string scenario)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var clockHost = CreateClockHost(factory);
            await using var failingHost = clockHost.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
                services.AddDbContext<ApplicationDbContext>(options => options.AddInterceptors(new InvalidRejectionHistory()))));
            var host = scenario == "rollback" ? failingHost : clockHost;
            using var customer = IdentityRegistrationTests.Client(host);
            using var owner = IdentityRegistrationTests.Client(host);
            await LoginAsync(customer, "buyer");
            await LoginAsync(owner, "owner1");
            var id = await PlaceRestaurantOrderAsync(customer, database);
            var path = "/MyRestaurant/Orders/" + id + "/Reject";
            var html = await owner.GetStringAsync(path);
            Assert.Contains("Reject this order?", html);
            var version = WebUtility.HtmlDecode(Regex.Match(html, "name=\"Form.RowVersion\" value=\"([^\"]+)\"").Groups[1].Value);
            Assert.NotEmpty(version);
            var fields = new Dictionary<string, string>
            {
                ["Form.RowVersion"] = version, ["Form.Reason"] = " x ",
                ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(owner, path)
            };
            using var invalid = await owner.PostAsync(path, new FormUrlEncodedContent(fields));
            Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
            Assert.Contains("between 3 and 500 characters", await invalid.Content.ReadAsStringAsync());

            await using (var db = database.Context())
            {
                Assert.Equal(OrderStatus.New, (await db.Orders.SingleAsync()).Status);
                if (scenario == "paid")
                {
                    var payment = await db.Payments.SingleAsync();
                    payment.Status = PaymentStatus.Paid;
                    payment.CollectedAtUtc = DateTime.UtcNow;
                    payment.CollectedByUserId = "courier";
                }
                if (scenario == "pending-block")
                {
                    (await db.Users.FindAsync("owner1"))!.IsBlockPending = true;
                }
                await db.SaveChangesAsync();
            }
            fields["Form.Reason"] = "  Kitchen issue  ";
            await PostOwnerOrderAsync(owner, path, fields);
            await using var verify = database.Context();
            bool success = scenario == "success";
            Assert.Equal(success ? OrderStatus.Rejected : OrderStatus.New, (await verify.Orders.SingleAsync()).Status);
            Assert.Equal(success ? PaymentStatus.Cancelled : scenario == "paid" ? PaymentStatus.Paid : PaymentStatus.Pending,
                (await verify.Payments.SingleAsync()).Status);
            Assert.Equal(success ? DeliveryStatus.Cancelled : DeliveryStatus.AwaitingCourier, (await verify.Deliveries.SingleAsync()).Status);
            var orderHistory = await verify.Set<OrderStatusHistory>().Where(h => h.ToStatus == OrderStatus.Rejected).ToListAsync();
            var deliveryHistory = await verify.Set<DeliveryStatusHistory>().Where(h => h.ToStatus == DeliveryStatus.Cancelled).ToListAsync();
            Assert.Equal(success ? 1 : 0, orderHistory.Count);
            Assert.Equal(orderHistory.Count, deliveryHistory.Count);
            if (success)
            {
                Assert.Equal("Kitchen issue", orderHistory.Single().Reason);
                Assert.Equal(orderHistory.Single().Reason, deliveryHistory.Single().Reason);
                Assert.Equal("owner1", deliveryHistory.Single().ChangedByUserId);
                Assert.Equal(orderHistory.Single().ChangedAtUtc, deliveryHistory.Single().ChangedAtUtc);
                Assert.Contains("Rejected", await customer.GetStringAsync("/CustomerOrders/Details/" + id));
                await PostOwnerOrderAsync(owner, path, fields);
                Assert.Single(await verify.Set<OrderStatusHistory>().Where(h => h.ToStatus == OrderStatus.Rejected).ToListAsync());
            }
        }

        [Fact]
        public async Task RestaurantOrders_AcceptanceAndCustomerCancellationCannotBothSucceed()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var host = CreateClockHost(factory);
            using var owner = IdentityRegistrationTests.Client(host);
            using var customer = IdentityRegistrationTests.Client(host);
            await LoginAsync(owner, "owner1");
            await LoginAsync(customer, "buyer");
            var id = await PlaceRestaurantOrderAsync(customer, database);
            var ownerPath = "/MyRestaurant/Orders/" + id;
            var ownerFields = await OwnerOrderFieldsAsync(owner, ownerPath);
            var cancelPath = "/CustomerOrders/Cancel/" + id;
            var customerFields = new Dictionary<string, string>
            {
                ["Form.Id"] = id.ToString(), ["Form.RowVersion"] = ownerFields["rowVersion"],
                ["Form.Reason"] = "Changed plans",
                ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(customer, cancelPath)
            };
            var responses = await Task.WhenAll(owner.PostAsync(ownerPath + "/Accept", new FormUrlEncodedContent(ownerFields)),
                customer.PostAsync("/CustomerOrders/Cancel", new FormUrlEncodedContent(customerFields)));
            foreach (var response in responses)
            {
                using (response)
                {
                    Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
                }
            }
            await using var db = database.Context();
            var order = await db.Orders.SingleAsync();
            Assert.Contains(order.Status, new[] { OrderStatus.Accepted, OrderStatus.Cancelled });
            var transition = await db.Set<OrderStatusHistory>().SingleAsync(h => h.FromStatus == OrderStatus.New);
            Assert.Equal(order.Status, transition.ToStatus);
            bool cancelled = order.Status == OrderStatus.Cancelled;
            Assert.Equal(cancelled ? PaymentStatus.Cancelled : PaymentStatus.Pending, (await db.Payments.SingleAsync()).Status);
            Assert.Equal(cancelled ? DeliveryStatus.Cancelled : DeliveryStatus.AwaitingCourier, (await db.Deliveries.SingleAsync()).Status);
        }

        private static async Task<int> PlaceRestaurantOrderAsync(HttpClient client, SqlTestDatabase database)
        {
            await SelectDistrictAsync(client, 1);
            using var added = await AddAsync(client, 1, 1);
            Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
            var checkout = await CheckoutFieldsAsync(client);
            checkout["AddressId"] = "0";
            checkout["DeliveryAreaId"] = "1";
            checkout["StreetAddress"] = "Synthetic checkout street 42";
            using var placed = await client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(checkout));
            Assert.Contains("/Checkout/Confirmation", placed.Headers.Location!.OriginalString);
            await using var db = database.Context();
            return (await db.Orders.SingleAsync()).Id;
        }

        private static async Task<Dictionary<string, string>> OwnerOrderFieldsAsync(HttpClient client, string path)
        {
            var html = await client.GetStringAsync(path);
            var version = WebUtility.HtmlDecode(Regex.Match(html, "name=\"rowVersion\" value=\"([^\"]+)\"").Groups[1].Value);
            Assert.NotEmpty(version);
            return new Dictionary<string, string>
            {
                ["rowVersion"] = version,
                ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(client, path)
            };
        }

        private static async Task PostOwnerOrderAsync(HttpClient client, string path, Dictionary<string, string> fields)
        {
            using var response = await client.PostAsync(path, new FormUrlEncodedContent(fields));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        private class InvalidRejectionHistory : SaveChangesInterceptor
        {
            public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
                InterceptionResult<int> result, CancellationToken cancellationToken = default)
            {
                foreach (var entry in eventData.Context!.ChangeTracker.Entries<DeliveryStatusHistory>()
                    .Where(e => e.State == EntityState.Added && e.Entity.ToStatus == DeliveryStatus.Cancelled))
                {
                    entry.Entity.Reason = new string('x', 1001);
                }
                return ValueTask.FromResult(result);
            }
        }

        [Theory]
        [InlineData("cancel")]
        [InlineData("accepted")]
        [InlineData("paid")]
        public async Task CustomerOrders_EnforcesOwnershipSnapshotsAndCancellation(string scenario)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var host = CreateClockHost(factory);
            using var customer = IdentityRegistrationTests.Client(host);
            using var other = IdentityRegistrationTests.Client(host);
            using var anonymous = await customer.GetAsync("/CustomerOrders");
            Assert.Equal(HttpStatusCode.Redirect, anonymous.StatusCode);
            await LoginAsync(customer, "owner1");
            await SelectDistrictAsync(customer, 1);
            using var added = await AddAsync(customer, 1, 1);
            Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
            var checkout = await CheckoutFieldsAsync(customer);
            checkout["AddressId"] = "0";
            checkout["DeliveryAreaId"] = "1";
            checkout["StreetAddress"] = "Synthetic checkout street 42";
            using var placed = await customer.PostAsync("/Checkout/Place", new FormUrlEncodedContent(checkout));
            Assert.Contains("/Checkout/Confirmation", placed.Headers.Location!.OriginalString);

            int id;
            await using (var db = database.Context())
            {
                id = (await db.Orders.SingleAsync()).Id;
                (await db.Restaurants.FindAsync(1))!.Name = "Renamed restaurant";
                (await db.Dishes.FindAsync(1))!.Name = "Renamed dish";
                (await db.Dishes.FindAsync(1))!.Price = 99m;
                (await db.Users.FindAsync("owner1"))!.FirstName = "Updated";
                await db.SaveChangesAsync();
            }

            var list = await customer.GetStringAsync("/CustomerOrders");
            Assert.Contains("Kitchen 1", list);
            Assert.Contains("No past orders yet", list);
            var path = "/CustomerOrders/Details/" + id;
            var details = await customer.GetStringAsync(path);
            foreach (var value in new[] { "Kitchen 1", "Dish 1", "6,25 EUR", "2,50 EUR", "8,75 EUR", "Pending",
                "Synthetic Account", "Synthetic checkout street 42", "1234567", "Please ring", "Status history", " UTC" })
            {
                Assert.Contains(value, details);
            }
            Assert.DoesNotContain("Renamed", details);
            Assert.DoesNotContain("Updated Account", details);
            await LoginAsync(other, "buyer");
            Assert.DoesNotContain("Kitchen 1", await other.GetStringAsync("/CustomerOrders"));
            using var foreign = await other.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
            var cancelPath = "/CustomerOrders/Cancel/" + id;
            var html = await customer.GetStringAsync(cancelPath);
            Assert.Contains("Cancel this order?", html);
            var version = WebUtility.HtmlDecode(Regex.Match(html, "name=\"Form.RowVersion\" value=\"([^\"]+)\"").Groups[1].Value);
            Assert.NotEmpty(version);
            var form = new Dictionary<string, string>
            {
                ["Form.Id"] = id.ToString(), ["Form.RowVersion"] = version, ["Form.Reason"] = "Changed plans",
                ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(customer, cancelPath)
            };
            var foreignForm = new Dictionary<string, string>(form)
            {
                ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(other, "/CustomerOrders")
            };
            using var foreignPost = await other.PostAsync("/CustomerOrders/Cancel", new FormUrlEncodedContent(foreignForm));
            Assert.Equal(HttpStatusCode.NotFound, foreignPost.StatusCode);
            using var csrf = await customer.PostAsync("/CustomerOrders/Cancel", new FormUrlEncodedContent(Array.Empty<KeyValuePair<string, string>>()));
            Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            form["Form.Reason"] = "x";
            using var invalid = await customer.PostAsync("/CustomerOrders/Cancel", new FormUrlEncodedContent(form));
            Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
            Assert.Contains("between 3 and 500 characters", await invalid.Content.ReadAsStringAsync());

            await using (var db = database.Context())
            {
                var order = await db.Orders.SingleAsync();
                Assert.Equal(OrderStatus.New, order.Status);
                if (scenario == "accepted")
                {
                    order.Status = OrderStatus.Accepted;
                }
                if (scenario == "paid")
                {
                    var payment = await db.Payments.SingleAsync();
                    payment.Status = PaymentStatus.Paid;
                    payment.CollectedAtUtc = DateTime.UtcNow;
                    payment.CollectedByUserId = "courier";
                }
                await db.SaveChangesAsync();
            }
            form["Form.Reason"] = "  Changed plans  ";
            var responses = await Task.WhenAll(
                customer.PostAsync("/CustomerOrders/Cancel", new FormUrlEncodedContent(form)),
                customer.PostAsync("/CustomerOrders/Cancel", new FormUrlEncodedContent(form)));
            foreach (var response in responses)
            {
                using (response)
                {
                    Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
                    Assert.Equal(path, response.Headers.Location!.OriginalString);
                }
            }

            await using var verify = database.Context();
            var expected = scenario == "cancel" ? OrderStatus.Cancelled : scenario == "accepted" ? OrderStatus.Accepted : OrderStatus.New;
            Assert.Equal(expected, (await verify.Orders.SingleAsync()).Status);
            Assert.Equal(scenario == "cancel" ? DeliveryStatus.Cancelled : DeliveryStatus.AwaitingCourier, (await verify.Deliveries.SingleAsync()).Status);
            Assert.Equal(scenario == "cancel" ? PaymentStatus.Cancelled : scenario == "paid" ? PaymentStatus.Paid : PaymentStatus.Pending,
                (await verify.Payments.SingleAsync()).Status);
            var histories = await verify.Set<OrderStatusHistory>().Where(h => h.ToStatus == OrderStatus.Cancelled).ToListAsync();
            var deliveryHistories = await verify.Set<DeliveryStatusHistory>().Where(h => h.ToStatus == DeliveryStatus.Cancelled).ToListAsync();
            Assert.Equal(scenario == "cancel" ? 1 : 0, histories.Count);
            Assert.Equal(histories.Count, deliveryHistories.Count);
            if (scenario == "cancel")
            {
                Assert.Equal("Changed plans", histories.Single().Reason);
                Assert.Equal("owner1", histories.Single().ChangedByUserId);
                Assert.Equal(histories.Single().Reason, deliveryHistories.Single().Reason);
                Assert.Equal(histories.Single().ChangedAtUtc, deliveryHistories.Single().ChangedAtUtc);
                Assert.Contains("No active orders", await customer.GetStringAsync("/CustomerOrders"));
                Assert.DoesNotContain("Cancel order", await customer.GetStringAsync(path));
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Checkout_NewAddress_ValidatesAndPreservesInput_AndSavesOnlyWhenRequested(bool save)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var host = CreateClockHost(factory);
            using var client = IdentityRegistrationTests.Client(host);
            await LoginAsync(client, "buyer");
            await SelectDistrictAsync(client, 1);
            using (var added = await AddAsync(client, 1, 1))
            {
                Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
            }

            var page = await client.GetStringAsync("/Checkout");
            Assert.Contains("Use a different address", page);
            Assert.Contains("Save this address for future orders", page);
            Assert.DoesNotContain("checked", Regex.Match(page, "<input[^>]*name=\"SaveAddress\"[^>]*>").Value);
            var fields = await CheckoutFieldsAsync(client);
            fields["AddressId"] = "0";
            fields["DeliveryAreaId"] = "99999";
            fields["StreetAddress"] = "Synthetic street 42";
            fields["Entrance"] = "A";
            fields["Floor"] = "2";
            fields["Apartment"] = "7";
            if (save)
            {
                fields["SaveAddress"] = "true";
            }
            using (var invalid = await client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields)))
            {
                Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
                Assert.Contains("Choose an active Sofia district", await invalid.Content.ReadAsStringAsync());
            }
            fields["DeliveryAreaId"] = "2";
            using (var uncovered = await client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields)))
            {
                Assert.Contains("cannot accept an order for this address", await uncovered.Content.ReadAsStringAsync());
            }
            fields["DeliveryAreaId"] = "1";
            fields["StreetAddress"] = "x";
            using (var invalid = await client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields)))
            {
                Assert.Contains("5 to 200 characters", await invalid.Content.ReadAsStringAsync());
            }
            fields["StreetAddress"] = "Synthetic street 42";
            await using (var db = database.Context())
            {
                Assert.Empty(await db.CustomerAddresses.ToListAsync());
                Assert.Empty(await db.Orders.ToListAsync());
                (await db.Restaurants.FindAsync(1))!.DeliveryFee = 4;
                await db.SaveChangesAsync();
            }
            using (var changed = await client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields)))
            {
                var html = await changed.Content.ReadAsStringAsync();
                Assert.Contains("prices have changed", html);
                Assert.Contains("value=\"Synthetic street 42\"", html);
                Assert.Contains("value=\"A\"", html);
                Assert.Contains("value=\"2\"", html);
                Assert.Contains("value=\"7\"", html);
                var checkbox = Regex.Match(html, "<input[^>]*name=\"SaveAddress\"[^>]*>").Value;
                Assert.Equal(save, checkbox.Contains("checked"));
                fields["Quote"] = WebUtility.HtmlDecode(Regex.Match(html, "name=\"Quote\" value=\"([^\"]+)\"").Groups[1].Value);
            }
            var concurrent = await Task.WhenAll(
                client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields)),
                client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields)));
            using var first = concurrent[0];
            using var second = concurrent[1];
            Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
            Assert.Contains("/Checkout/Confirmation", first.Headers.Location!.ToString());
            Assert.Equal(first.Headers.Location, second.Headers.Location);
            await using var read = database.Context();
            var snapshot = await read.OrderDeliveryAddresses.SingleAsync();
            Assert.Equal("Synthetic street 42", snapshot.StreetAddress);
            Assert.Equal("A", snapshot.Entrance);
            Assert.Equal("2", snapshot.Floor);
            Assert.Equal("7", snapshot.Apartment);
            Assert.Equal(1, snapshot.DeliveryAreaId);
            Assert.Equal(save ? 1 : 0, await read.CustomerAddresses.CountAsync());
            if (save)
            {
                var address = await read.CustomerAddresses.SingleAsync();
                Assert.Equal("buyer", address.UserId);
                Assert.Equal(snapshot.StreetAddress, address.StreetAddress);
            }
            Assert.Empty(await read.CartItems.ToListAsync());
        }

        [Fact]
        public async Task Checkout_OwnerPlacesOrder_RejectsChangedQuoteAndReplaysExactlyOnce()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using (var db = database.Context())
            {
                db.CustomerAddresses.Add(new CustomerAddress
                {
                    UserId = "owner1", DeliveryAreaId = 1, StreetAddress = "Synthetic street 12",
                    Entrance = "A", DeliveryInstructions = "Ring bell"
                });
                await db.SaveChangesAsync();
            }
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var host = CreateClockHost(factory);
            using var client = IdentityRegistrationTests.Client(host);
            await LoginAsync(client, "owner1");
            await SelectDistrictAsync(client, 1);
            using (var added = await AddAsync(client, 1, 1))
            {
                Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
            }
            var fields = await CheckoutFieldsAsync(client);
            await using (var db = database.Context())
            {
                (await db.Dishes.FindAsync(1))!.Price = 8.00m;
                (await db.Restaurants.FindAsync(1))!.DeliveryFee = 3.25m;
                await db.SaveChangesAsync();
            }
            using (var changed = await client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields)))
            {
                Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
                Assert.Contains("prices have changed", await changed.Content.ReadAsStringAsync());
            }
            await using (var db = database.Context())
            {
                Assert.Empty(await db.Orders.ToListAsync());
                Assert.Single(await db.CartItems.ToListAsync());
            }

            fields = await CheckoutFieldsAsync(client);
            var concurrent = await Task.WhenAll(
                client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields)),
                client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields)));
            using var first = concurrent[0];
            using var second = concurrent[1];
            Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
            var confirmation = first.Headers.Location!.ToString();
            Assert.Contains("/Checkout/Confirmation", confirmation);
            Assert.Equal(confirmation, second.Headers.Location!.ToString());
            Assert.Contains("Thank you for your order", await client.GetStringAsync(confirmation));
            using var repeat = await client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields));
            Assert.Equal(confirmation, repeat.Headers.Location!.ToString());

            await using var read = database.Context();
            var order = await read.Orders.Include(o => o.Items).Include(o => o.DeliveryAddress)
                .Include(o => o.Payments).Include(o => o.Deliveries).ThenInclude(d => d.StatusHistory)
                .Include(o => o.StatusHistory).SingleAsync();
            Assert.Equal("owner1", order.CustomerId);
            Assert.Equal(OrderStatus.New, order.Status);
            Assert.Equal(11.25m, order.TotalAmount);
            Assert.Equal(8m, Assert.Single(order.Items).UnitPrice);
            Assert.Equal("Synthetic street 12", order.DeliveryAddress!.StreetAddress);
            Assert.Equal("Synthetic Account", order.DeliveryAddress.RecipientName);
            Assert.Equal("Ring bell", order.DeliveryAddress.DeliveryInstructions);
            Assert.Equal(PaymentStatus.Pending, Assert.Single(order.Payments).Status);
            Assert.Equal(DeliveryStatus.AwaitingCourier, Assert.Single(Assert.Single(order.Deliveries).StatusHistory).ToStatus);
            Assert.Equal(OrderStatus.New, Assert.Single(order.StatusHistory).ToStatus);
            Assert.Empty(await read.CartItems.ToListAsync());
            Assert.Null((await read.Carts.SingleAsync()).RestaurantId);
        }

        [Fact]
        public async Task Checkout_RejectsForeignAddressUnavailableDishAndFailedAtomicSave()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using (var db = database.Context())
            {
                db.CustomerAddresses.Add(new CustomerAddress { UserId = "buyer", DeliveryAreaId = 1, StreetAddress = "Buyer street 12" });
                await db.SaveChangesAsync();
                db.CustomerAddresses.Add(new CustomerAddress { UserId = "owner1", DeliveryAreaId = 1, StreetAddress = "Owner street 12" });
                await db.SaveChangesAsync();
            }
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var clockHost = CreateClockHost(factory);
            await using var host = clockHost.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
                services.AddDbContext<ApplicationDbContext>(options => options.AddInterceptors(new InvalidPayment()))));
            using var client = IdentityRegistrationTests.Client(host);
            using (var anonymous = await client.GetAsync("/Checkout"))
            {
                Assert.Equal(HttpStatusCode.Redirect, anonymous.StatusCode);
            }
            using (var anonymousPost = await client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(new Dictionary<string, string>())))
            {
                Assert.Equal(HttpStatusCode.Redirect, anonymousPost.StatusCode);
            }
            await LoginAsync(client, "buyer");
            await SelectDistrictAsync(client, 1);
            using (var added = await AddAsync(client, 1, 1))
            {
                Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
            }
            using (var csrf = await client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(new Dictionary<string, string>())))
            {
                Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            }
            var fields = await CheckoutFieldsAsync(client);
            fields["AddressId"] = "2";
            using (var foreign = await client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields)))
            {
                Assert.Contains("valid saved addresses", await foreign.Content.ReadAsStringAsync());
            }
            await using (var db = database.Context())
            {
                (await db.Dishes.FindAsync(1))!.IsAvailable = false;
                await db.SaveChangesAsync();
            }
            fields = await CheckoutFieldsAsync(client);
            using (var unavailable = await client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields)))
            {
                Assert.Contains("dish is unavailable", await unavailable.Content.ReadAsStringAsync());
            }
            await using (var db = database.Context())
            {
                (await db.Dishes.FindAsync(1))!.IsAvailable = true;
                await db.SaveChangesAsync();
            }
            fields = await CheckoutFieldsAsync(client);
            fields["AddressId"] = "0";
            fields["DeliveryAreaId"] = "1";
            fields["StreetAddress"] = "Rollback street 15";
            fields["SaveAddress"] = "true";
            using (var failed = await client.PostAsync("/Checkout/Place", new FormUrlEncodedContent(fields)))
            {
                Assert.Contains("order could not be saved", await failed.Content.ReadAsStringAsync());
            }
            await using var read = database.Context();
            Assert.Equal(2, await read.CustomerAddresses.CountAsync());
            Assert.Empty(await read.Orders.ToListAsync());
            Assert.Empty(await read.Payments.ToListAsync());
            Assert.Empty(await read.Deliveries.ToListAsync());
            Assert.Single(await read.CartItems.ToListAsync());
            Assert.Equal(1, (await read.Carts.SingleAsync()).RestaurantId);
        }

        private class InvalidPayment : SaveChangesInterceptor
        {
            public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
                InterceptionResult<int> result, CancellationToken cancellationToken = default)
            {
                foreach (var payment in eventData.Context!.ChangeTracker.Entries<Payment>().Where(p => p.State == EntityState.Added))
                {
                    payment.Entity.Amount = -1;
                }
                return ValueTask.FromResult(result);
            }
        }

        private static async Task<Dictionary<string, string>> CheckoutFieldsAsync(HttpClient client)
        {
            var html = await client.GetStringAsync("/Checkout");
            var quote = WebUtility.HtmlDecode(Regex.Match(html, "name=\"Quote\" value=\"([^\"]+)\"").Groups[1].Value);
            Assert.NotEmpty(quote);
            return new Dictionary<string, string>
            {
                ["Quote"] = quote, ["AddressId"] = "1", ["Phone"] = "1234567", ["Note"] = "Please ring",
                ["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(client, "/Checkout")
            };
        }

        [Fact]
        public async Task OwnerMenu_ActualAddFormPersistsDishAndDisablesAdditionAtQuantityLimit()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var clockHost = CreateClockHost(factory);
            using var client = IdentityRegistrationTests.Client(clockHost);
            await LoginAsync(client, "owner1");
            await SelectDistrictAsync(client, 1);

            var html = await client.GetStringAsync("/Restaurants/1");
            var form = Regex.Matches(html, "<form[^>]*class=\"menu-add-form\"[^>]*>.*?</form>", RegexOptions.Singleline)
                .Select(match => match.Value).Single(value => value.Contains("name=\"dishId\" value=\"1\""));
            var action = Regex.Match(form, "action=\"([^\"]+)\"").Groups[1].Value;
            Assert.NotEmpty(action);
            Assert.Contains("method=\"post\"", form);
            Assert.DoesNotContain("disabled=", form);
            var fields = Regex.Matches(form, "<input[^>]*name=\"([^\"]+)\"[^>]*value=\"([^\"]*)\"")
                .ToDictionary(match => match.Groups[1].Value, match => WebUtility.HtmlDecode(match.Groups[2].Value));
            Assert.Equal("1", fields["dishId"]);
            Assert.Equal("1", fields["restaurantId"]);
            Assert.NotEmpty(fields["__RequestVerificationToken"]);
            using (var added = await client.PostAsync(WebUtility.HtmlDecode(action), new FormUrlEncodedContent(fields)))
            {
                Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
                Assert.Equal("/Restaurants/1", added.Headers.Location!.ToString());
            }

            var cart = await ReadCartAsync(database, "owner1");
            Assert.Equal(1, cart.RestaurantId);
            var item = Assert.Single(cart.Items);
            Assert.Equal(1, item.Quantity);
            using (var update = await UpdateAsync(client, item.Id, 99, Version(cart)))
                Assert.Equal(HttpStatusCode.Redirect, update.StatusCode);

            html = await client.GetStringAsync("/Restaurants/1");
            form = Regex.Matches(html, "<form[^>]*class=\"menu-add-form\"[^>]*>.*?</form>", RegexOptions.Singleline)
                .Select(match => match.Value).Single(value => value.Contains("name=\"dishId\" value=\"1\""));
            Assert.Contains("disabled", form);
            Assert.Contains("limit of 99 portions", form);
            Assert.Equal(99, Assert.Single((await ReadCartAsync(database, "owner1")).Items).Quantity);
            using (var refused = await client.PostAsync(WebUtility.HtmlDecode(action), new FormUrlEncodedContent(fields)))
            {
                Assert.Equal(HttpStatusCode.Redirect, refused.StatusCode);
                Assert.Equal("/Cart", refused.Headers.Location!.ToString());
            }

            // A dish can remain available while the restaurant has paused orders.
            await using (var db = database.Context())
            {
                (await db.Restaurants.FindAsync(1))!.IsAcceptingOrders = false;
                await db.SaveChangesAsync();
            }

            html = await client.GetStringAsync("/Restaurants/1");
            form = Regex.Matches(html, "<form[^>]*class=\"menu-add-form\"[^>]*>.*?</form>", RegexOptions.Singleline)
                .Select(match => match.Value).Single(value => value.Contains("name=\"dishId\" value=\"2\""));
            Assert.Contains("disabled", form);
            Assert.Contains("The restaurant is not accepting orders.", form);
            Assert.Contains("cart-add-reason-2", form);
            Assert.Equal(99, Assert.Single((await ReadCartAsync(database, "owner1")).Items).Quantity);
        }

        [Fact]
        public async Task MenuAdd_QuantityTotalsPersistenceAndRemoval()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var clockHost = CreateClockHost(factory);
            using var client = IdentityRegistrationTests.Client(clockHost);
            await LoginAsync(client, "owner1");
            await SelectDistrictAsync(client, 1);

            Assert.Contains("Add to cart", await client.GetStringAsync("/Restaurants/1"));
            using (var added = await AddAsync(client, 1, 1))
            {
                Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
                Assert.Equal("/Restaurants/1", added.Headers.Location!.ToString());
            }
            using (var repeated = await AddAsync(client, 1, 1))
            {
                Assert.Equal(HttpStatusCode.Redirect, repeated.StatusCode);
            }
            var cart = await ReadCartAsync(database, "owner1");
            var item = Assert.Single(cart.Items);
            Assert.Equal(2, item.Quantity);
            var html = WebUtility.HtmlDecode(await client.GetStringAsync("/Cart"));
            Assert.Contains("12,50 EUR", html);
            Assert.Contains("2,50 EUR", html);
            Assert.Contains("15,00 EUR", html);
            Assert.Contains("aria-label=\"Shopping cart, 2 items\"", html);
            Assert.Contains("No image", html);

            foreach (var invalid in new[] { "0", "100", "malformed", "-1" })
            {
                using var failed = await PostCartAsync(client, "/Cart/UpdateQuantity", new()
                {
                    ["itemId"] = item.Id.ToString(), ["quantity"] = invalid, ["rowVersion"] = Version(cart)
                });
                Assert.Equal(HttpStatusCode.Redirect, failed.StatusCode);
                Assert.Equal(2, Assert.Single((await ReadCartAsync(database, "owner1")).Items).Quantity);
            }

            using (var update = await UpdateAsync(client, item.Id, 99, Version(cart)))
                Assert.Equal(HttpStatusCode.Redirect, update.StatusCode);
            cart = await ReadCartAsync(database, "owner1");
            Assert.Equal(99, Assert.Single(cart.Items).Quantity);
            using (var capped = await AddAsync(client, 1, 1))
                Assert.Equal(HttpStatusCode.Redirect, capped.StatusCode);
            Assert.Equal(99, Assert.Single((await ReadCartAsync(database, "owner1")).Items).Quantity);
            using (var decrease = await UpdateAsync(client, item.Id, 1, Version(cart)))
                Assert.Equal(HttpStatusCode.Redirect, decrease.StatusCode);
            cart = await ReadCartAsync(database, "owner1");
            Assert.Equal(1, Assert.Single(cart.Items).Quantity);

            await using (var db = database.Context())
            {
                (await db.Dishes.FindAsync(1))!.Price = 8.00m;
                (await db.Restaurants.FindAsync(1))!.DeliveryFee = 3.25m;
                await db.SaveChangesAsync();
            }

            var token = await IdentityRegistrationTests.TokenAsync(client, "/Cart");
            using (var logout = await client.PostAsync("/Identity/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            })))
                Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
            using (var anonymous = await client.GetAsync("/Cart"))
                Assert.Equal(HttpStatusCode.Redirect, anonymous.StatusCode);

            await LoginAsync(client, "owner1");
            html = WebUtility.HtmlDecode(await client.GetStringAsync("/Cart"));
            Assert.Contains("11,25 EUR", html);
            Assert.Contains("Choose a delivery address", html);
            Assert.Equal(1, Assert.Single((await ReadCartAsync(database, "owner1")).Items).Quantity);

            using (var removed = await PostCartAsync(client, "/Cart/Remove", new()
            {
                ["itemId"] = item.Id.ToString(), ["rowVersion"] = Version(cart)
            }))
                Assert.Equal(HttpStatusCode.Redirect, removed.StatusCode);

            cart = await ReadCartAsync(database, "owner1");
            Assert.Empty(cart.Items);
            Assert.Null(cart.RestaurantId);
            Assert.Contains("Your cart is empty", await client.GetStringAsync("/Cart"));
        }

        [Fact]
        public async Task ReplacementAndClear_RequireConfirmationAndRejectStaleCommands()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var clockHost = CreateClockHost(factory);
            using var client = IdentityRegistrationTests.Client(clockHost);
            await LoginAsync(client, "buyer");
            await SelectDistrictAsync(client, 1);
            using (var added = await AddAsync(client, 1, 1))
                Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
            var original = await ReadCartAsync(database, "buyer");
            using (var confirmation = await AddAsync(client, 3, 2))
            {
                Assert.Equal(HttpStatusCode.OK, confirmation.StatusCode);
                var html = await confirmation.Content.ReadAsStringAsync();
                Assert.Contains("Start a new cart?", html);
                Assert.Contains("Keep my cart", html);
                Assert.Contains("Kitchen 1", html);
                Assert.Contains("Kitchen 2", html);
            }

            // Declining navigates back without any mutation.
            Assert.Contains("Kitchen 1", await client.GetStringAsync("/Cart"));
            Assert.Equal(1, (await ReadCartAsync(database, "buyer")).RestaurantId);
            using (var add = await AddAsync(client, 2, 1))
                Assert.Equal(HttpStatusCode.Redirect, add.StatusCode);
            using (var stale = await ReplaceAsync(client, 3, 2, Version(original)))
                Assert.Equal(HttpStatusCode.Redirect, stale.StatusCode);
            var current = await ReadCartAsync(database, "buyer");
            Assert.Equal(2, current.Items.Count);

            using (var confirmation = await AddAsync(client, 3, 2))
                Assert.Equal(HttpStatusCode.OK, confirmation.StatusCode);
            using (var replace = await ReplaceAsync(client, 3, 2, Version(current)))
                Assert.Equal(HttpStatusCode.Redirect, replace.StatusCode);
            var replaced = await ReadCartAsync(database, "buyer");
            Assert.Equal(2, replaced.RestaurantId);
            Assert.Equal(3, Assert.Single(replaced.Items).DishId);
            using (var repeated = await ReplaceAsync(client, 3, 2, Version(current)))
                Assert.Equal(HttpStatusCode.Redirect, repeated.StatusCode);
            Assert.Equal(1, Assert.Single((await ReadCartAsync(database, "buyer")).Items).Quantity);

            Assert.Contains("Clear your cart?", await client.GetStringAsync("/Cart/ConfirmClear"));
            Assert.Single((await ReadCartAsync(database, "buyer")).Items);
            using (var clear = await PostCartAsync(client, "/Cart/Clear", new() { ["rowVersion"] = Version(replaced) }))
                Assert.Equal(HttpStatusCode.Redirect, clear.StatusCode);
            Assert.Empty((await ReadCartAsync(database, "buyer")).Items);
        }

        [Fact]
        public async Task Eligibility_OwnershipAndAntiforgeryAreEnforced()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var clockHost = CreateClockHost(factory);
            using var buyer = IdentityRegistrationTests.Client(clockHost);
            using var other = IdentityRegistrationTests.Client(clockHost);
            using var admin = IdentityRegistrationTests.Client(clockHost);
            using var anonymous = IdentityRegistrationTests.Client(clockHost);
            using (var denied = await anonymous.GetAsync("/Cart"))
                Assert.Contains("/Identity/Account/Login", denied.Headers.Location!.ToString());
            using var courier = IdentityRegistrationTests.Client(clockHost);
            await LoginAsync(courier, "courier");
            await SelectDistrictAsync(courier, 1);
            using (var added = await AddAsync(courier, 1, 1))
                Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
            Assert.Equal(1, Assert.Single((await ReadCartAsync(database, "courier")).Items).Quantity);

            await LoginAsync(admin, "admin");
            using (var denied = await admin.GetAsync("/Cart"))
                Assert.Contains("AccessDenied", denied.Headers.Location!.ToString());

            await LoginAsync(buyer, "buyer");
            await LoginAsync(other, "owner2");
            await SelectDistrictAsync(buyer, 1);
            await SelectDistrictAsync(other, 1);
            using (var csrf = await buyer.PostAsync("/Cart/Add", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["dishId"] = "1", ["restaurantId"] = "1"
            })))
                Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);

            using (var forged = await AddAsync(buyer, 3, 1))
                Assert.Equal(HttpStatusCode.Redirect, forged.StatusCode);
            using (var added = await AddAsync(buyer, 1, 1))
                Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
            using (var added = await AddAsync(other, 3, 2))
                Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);

            var first = await ReadCartAsync(database, "buyer");
            var second = await ReadCartAsync(database, "owner2");
            using (var forged = await UpdateAsync(other, Assert.Single(first.Items).Id, 25, Version(second)))
                Assert.Equal(HttpStatusCode.Redirect, forged.StatusCode);
            using (var forged = await PostCartAsync(other, "/Cart/Remove", new()
            {
                ["itemId"] = Assert.Single(first.Items).Id.ToString(), ["rowVersion"] = Version(second)
            }))
                Assert.Equal(HttpStatusCode.Redirect, forged.StatusCode);
            Assert.Equal(1, Assert.Single((await ReadCartAsync(database, "buyer")).Items).Quantity);
            Assert.Equal(1, Assert.Single((await ReadCartAsync(database, "owner2")).Items).Quantity);

            await using (var db = database.Context())
            {
                (await db.Users.FindAsync("buyer"))!.IsBlockPending = true;
                await db.SaveChangesAsync();
            }
            using (var blocked = await buyer.GetAsync("/Cart"))
                Assert.Contains("AccessDenied", blocked.Headers.Location!.ToString());
            await using var scope = clockHost.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<ICartService>();
            Assert.NotNull((await service.AddDishAsync("buyer", 1, 1, 1)).Error);
            Assert.Null(await service.GetCartAsync("buyer", 1));
            Assert.Null(await service.GetItemCountAsync("admin"));

            await using (var db = database.Context())
            {
                (await db.Users.FindAsync("owner2"))!.IsActive = false;
                await db.SaveChangesAsync();
            }
            using (var inactive = await other.GetAsync("/Cart"))
                Assert.Contains("AccessDenied", inactive.Headers.Location!.ToString());
            await using var inactiveScope = clockHost.Services.CreateAsyncScope();
            Assert.NotNull((await inactiveScope.ServiceProvider.GetRequiredService<ICartService>()
                .AddDishAsync("owner2", 3, 2, 1)).Error);
        }

        [Fact]
        public async Task AvailabilityAndAddressChanges_PreserveExistingItems()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var clockHost = CreateClockHost(factory);
            using var client = IdentityRegistrationTests.Client(clockHost);
            await LoginAsync(client, "buyer");
            await SelectDistrictAsync(client, 1);
            using (var added = await AddAsync(client, 1, 1))
                Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
            using (var added = await AddAsync(client, 1, 1))
                Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);

            await SelectDistrictAsync(client, 2);
            var cart = await ReadCartAsync(database, "buyer");
            Assert.Equal(2, Assert.Single(cart.Items).Quantity);
            var unavailableCart = await client.GetStringAsync("/Cart");
            Assert.Contains("unavailable for your selected delivery district", unavailableCart);
            Assert.DoesNotContain("View menu", unavailableCart);
            using (var denied = await UpdateAsync(client, Assert.Single(cart.Items).Id, 3, Version(cart)))
                Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
            Assert.Equal(2, Assert.Single((await ReadCartAsync(database, "buyer")).Items).Quantity);
            await SelectDistrictAsync(client, 1);

            // Exercise every distinct catalog eligibility condition with otherwise valid data.
            for (var scenario = 0; scenario < 10; scenario++)
            {
                await using (var db = database.Context())
                {
                    var restaurant = (await db.Restaurants.FindAsync(1))!;
                    var dish = (await db.Dishes.FindAsync(1))!;
                    var category = (await db.MenuCategories.FindAsync(1))!;
                    var coverage = await db.RestaurantDeliveryAreas.SingleAsync(link => link.RestaurantId == 1);
                    restaurant.IsActive = scenario != 0;
                    restaurant.ApprovalStatus = scenario == 1 ? ApprovalStatus.Pending : ApprovalStatus.Approved;
                    restaurant.IsAcceptingOrders = scenario != 2;
                    dish.IsAvailable = scenario != 3;
                    dish.IsActive = scenario != 4;
                    category.IsActive = scenario != 5;
                    coverage.IsActive = scenario != 6;
                    var period = await db.RestaurantWorkingPeriods.SingleOrDefaultAsync(period =>
                        period.RestaurantId == 1 && period.DayOfWeek == DayOfWeek.Monday);
                    if (scenario == 8)
                    {
                        db.RestaurantWorkingPeriods.Remove(period!);
                    }
                    else if (period != null)
                    {
                        period.ClosesAt = scenario == 7 ? new TimeOnly(1, 0) : new TimeOnly(23, 59);
                    }
                    if (scenario == 9)
                    {
                        db.RestaurantWorkingPeriods.Add(new RestaurantWorkingPeriod
                        {
                            RestaurantId = 1, DayOfWeek = DayOfWeek.Monday,
                            OpensAt = new TimeOnly(0, 0), ClosesAt = new TimeOnly(23, 59)
                        });
                    }
                    (await db.DeliveryAreas.FindAsync(1))!.IsActive = scenario != 9;
                    await db.SaveChangesAsync();
                }
                using (var refused = await AddAsync(client, 1, 1))
                    Assert.Equal(HttpStatusCode.Redirect, refused.StatusCode);
                Assert.Equal(2, Assert.Single((await ReadCartAsync(database, "buyer")).Items).Quantity);
            }

            cart = await ReadCartAsync(database, "buyer");
            using (var decrease = await UpdateAsync(client, Assert.Single(cart.Items).Id, 1, Version(cart)))
                Assert.Equal(HttpStatusCode.Redirect, decrease.StatusCode);
            Assert.Equal(1, Assert.Single((await ReadCartAsync(database, "buyer")).Items).Quantity);
        }

        [Fact]
        public async Task ConcurrentAddsAndStaleUpdates_CannotCreateDuplicateLinesOrLoseSuccessfulWrites()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var clockHost = CreateClockHost(factory);
            await using var firstScope = clockHost.Services.CreateAsyncScope();
            await using var secondScope = clockHost.Services.CreateAsyncScope();
            var firstService = firstScope.ServiceProvider.GetRequiredService<ICartService>();
            var secondService = secondScope.ServiceProvider.GetRequiredService<ICartService>();
            var additions = await Task.WhenAll(firstService.AddDishAsync("buyer", 1, 1, 1),
                secondService.AddDishAsync("buyer", 1, 1, 1));
            var cart = await ReadCartAsync(database, "buyer");
            Assert.Equal(additions.Count(result => result.Error == null), Assert.Single(cart.Items).Quantity);
            Assert.InRange(cart.Items.Single().Quantity, 1, 2);

            // Competing additions of a new line to an already existing cart share its parent version.
            await using (var lineScope1 = clockHost.Services.CreateAsyncScope())
            await using (var lineScope2 = clockHost.Services.CreateAsyncScope())
            {
                var one = lineScope1.ServiceProvider.GetRequiredService<ICartService>();
                var two = lineScope2.ServiceProvider.GetRequiredService<ICartService>();
                var results = await Task.WhenAll(one.AddDishAsync("buyer", 2, 1, 1), two.AddDishAsync("buyer", 2, 1, 1));
                var current = await ReadCartAsync(database, "buyer");
                var newLine = Assert.Single(current.Items, item => item.DishId == 2);
                Assert.Equal(results.Count(result => result.Error == null), newLine.Quantity);
                Assert.Equal(2, current.Items.Count);
            }

            cart = await ReadCartAsync(database, "buyer");
            var firstItem = cart.Items.Single(item => item.DishId == 1);
            await using var thirdScope = clockHost.Services.CreateAsyncScope();
            await using var fourthScope = clockHost.Services.CreateAsyncScope();
            var third = thirdScope.ServiceProvider.GetRequiredService<ICartService>();
            var fourth = fourthScope.ServiceProvider.GetRequiredService<ICartService>();
            var updates = await Task.WhenAll(third.UpdateQuantityAsync("buyer", firstItem.Id, 8, 1, Version(cart)),
                fourth.UpdateQuantityAsync("buyer", firstItem.Id, 9, 1, Version(cart)));
            Assert.Single(updates, error => error == null);
            Assert.Contains((await ReadCartAsync(database, "buyer")).Items.Single(item => item.DishId == 1).Quantity, new[] { 8, 9 });
        }

        [Fact]
        public async Task ReplacementSaveFailure_RollsBackOriginalCartAndItems()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SetupAsync(database);
            await using var factory = new TestApplicationFactory(database.ConnectionString);
            await using var clockHost = CreateClockHost(factory);
            await using (var scope = clockHost.Services.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<ICartService>();
                Assert.Null((await service.AddDishAsync("buyer", 1, 1, 1)).Error);
            }
            var before = await ReadCartAsync(database, "buyer");
            // Delete an unused target dish after validation to cause a real FK failure during the replacement save.
            await using var host = clockHost.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
                services.AddDbContext<ApplicationDbContext>(options => options.AddInterceptors(new RemoveTargetDish(database)))));
            await using (var scope = host.Services.CreateAsyncScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<ICartService>();
                Assert.NotNull(await service.ReplaceCartAsync("buyer", 3, 2, 1, Version(before)));
            }
            var after = await ReadCartAsync(database, "buyer");
            Assert.Equal(before.RestaurantId, after.RestaurantId);
            Assert.Equal(before.RowVersion, after.RowVersion);
            Assert.Equal(before.Items.Single().Id, after.Items.Single().Id);
            Assert.Equal(before.Items.Single().Quantity, after.Items.Single().Quantity);
        }

        private class RemoveTargetDish : SaveChangesInterceptor
        {
            private readonly SqlTestDatabase database;

            public RemoveTargetDish(SqlTestDatabase database)
            {
                this.database = database;
            }

            public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
                InterceptionResult<int> result, CancellationToken cancellationToken = default)
            {
                if (eventData.Context!.ChangeTracker.Entries<CartItem>().Any(item => item.State == EntityState.Added && item.Entity.DishId == 3))
                {
                    await using var db = database.Context();
                    db.Dishes.Remove((await db.Dishes.FindAsync(3))!);
                    await db.SaveChangesAsync(cancellationToken);
                }
                return result;
            }
        }

        private static WebApplicationFactory<DishDrop.Web.Program> CreateClockHost(TestApplicationFactory factory)
        {
            return factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<IPublicCatalogService>();
                services.AddScoped<IPublicCatalogService>(provider => new PublicCatalogService(
                    provider.GetRequiredService<ApplicationDbContext>(),
                    new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero)));
            }));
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
            foreach (var id in new[] { "buyer", "owner1", "owner2", "admin", "courier" })
            {
                var user = new ApplicationUser
                {
                    Id = id, UserName = id + "@example.invalid", Email = id + "@example.invalid",
                    FirstName = "Synthetic", LastName = "Account"
                };
                Assert.True((await users.CreateAsync(user, "Abcdefg1!")).Succeeded);
                Assert.True((await users.AddToRoleAsync(user, id == "admin" ? RoleNames.Admin : RoleNames.Customer)).Succeeded);
                if (id == "courier")
                {
                    Assert.True((await users.AddToRoleAsync(user, RoleNames.Courier)).Succeeded);
                }
                if (id.StartsWith("owner"))
                {
                    Assert.True((await users.AddToRoleAsync(user, RoleNames.Restaurant)).Succeeded);
                }
            }

            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.DeliveryAreas.AddRange(new DeliveryArea { Name = "District A", NormalizedName = "DISTRICT A" },
                new DeliveryArea { Name = "District B", NormalizedName = "DISTRICT B" });
            await db.SaveChangesAsync();

            for (var id = 1; id <= 2; id++)
            {
                var restaurant = new Restaurant
                {
                    OwnerId = "owner" + id, Name = "Kitchen " + id, Slug = "kitchen-" + id,
                    Description = "Synthetic restaurant description", Address = "Synthetic street 12",
                    PhoneNumber = "1234567", DeliveryAreaId = 2, DeliveryFee = 2.50m,
                    ApprovalStatus = ApprovalStatus.Approved, IsAcceptingOrders = true
                };
                db.Restaurants.Add(restaurant);
                db.RestaurantDeliveryAreas.Add(new RestaurantDeliveryArea { Restaurant = restaurant, DeliveryAreaId = 1 });
                foreach (var day in Enum.GetValues<DayOfWeek>())
                {
                    db.RestaurantWorkingPeriods.Add(new RestaurantWorkingPeriod
                    {
                        Restaurant = restaurant, DayOfWeek = day, OpensAt = new TimeOnly(0, 0), ClosesAt = new TimeOnly(23, 59)
                    });
                }
                var category = new MenuCategory { Restaurant = restaurant, Name = "Main dishes", NormalizedName = "MAIN DISHES" };
                db.Dishes.Add(new Dish
                {
                    MenuCategory = category, Name = "Dish " + id, Description = "Synthetic dish description",
                    PortionText = "300 g", Price = 6.25m
                });
                if (id == 1)
                {
                    db.Dishes.Add(new Dish
                    {
                        MenuCategory = category, Name = "Extra dish", Description = "Synthetic dish description",
                        PortionText = "300 g", Price = 4.00m
                    });
                }
                await db.SaveChangesAsync();
            }
        }

        private static async Task LoginAsync(HttpClient client, string id)
        {
            using var response = await IdentityRegistrationTests.PostAsync(client, "/Identity/Account/Login", new()
            {
                ["Input.Email"] = id + "@example.invalid", ["Input.Password"] = "Abcdefg1!"
            });
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        private static async Task SelectDistrictAsync(HttpClient client, int districtId)
        {
            using var response = await IdentityRegistrationTests.PostAsync(client, "/Restaurants/Location", new()
            {
                ["StreetAddress"] = "Synthetic street 12", ["DistrictId"] = districtId.ToString()
            });
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        private static async Task<HttpResponseMessage> PostCartAsync(HttpClient client, string action, Dictionary<string, string> fields)
        {
            fields["__RequestVerificationToken"] = await IdentityRegistrationTests.TokenAsync(client, "/Cart");
            return await client.PostAsync(action, new FormUrlEncodedContent(fields));
        }

        private static Task<HttpResponseMessage> AddAsync(HttpClient client, int dishId, int restaurantId)
        {
            return PostCartAsync(client, "/Cart/Add", new()
            {
                ["dishId"] = dishId.ToString(), ["restaurantId"] = restaurantId.ToString(), ["price"] = "0", ["userId"] = "admin"
            });
        }

        private static Task<HttpResponseMessage> ReplaceAsync(HttpClient client, int dishId, int restaurantId, string version)
        {
            return PostCartAsync(client, "/Cart/Replace", new()
            {
                ["dishId"] = dishId.ToString(), ["restaurantId"] = restaurantId.ToString(), ["rowVersion"] = version
            });
        }

        private static Task<HttpResponseMessage> UpdateAsync(HttpClient client, int itemId, int quantity, string version)
        {
            return PostCartAsync(client, "/Cart/UpdateQuantity", new()
            {
                ["itemId"] = itemId.ToString(), ["quantity"] = quantity.ToString(), ["rowVersion"] = version
            });
        }

        private static async Task<Cart> ReadCartAsync(SqlTestDatabase database, string userId)
        {
            await using var db = database.Context();
            return await db.Carts.AsNoTracking().Include(cart => cart.Items).SingleAsync(cart => cart.UserId == userId);
        }

        private static string Version(Cart cart) => Convert.ToBase64String(cart.RowVersion);
    }
}
