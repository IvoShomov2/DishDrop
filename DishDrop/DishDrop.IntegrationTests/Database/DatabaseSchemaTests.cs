using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using DishDrop.Data.Seeding;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class DatabaseSchemaTests
    {
        private const string LegacyMigration = "00000000000000_CreateIdentitySchema";

        internal static async Task SeedAsync(SqlTestDatabase database, bool demo = true)
        {
            await using var services = database.Services();
            await using var scope = services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>()
                .SeedAsync(demo, demo ? Guid.NewGuid().ToString("N") + "aA1!" : null);
        }

        [Fact]
        public async Task EmptyDatabase_MigratesToExactly21BusinessAnd7IdentityTables()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var db = database.Context();
            Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
            Assert.False(db.Database.HasPendingModelChanges());
            Assert.Equal(28, await db.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS [Value] FROM sys.tables WHERE name <> '__EFMigrationsHistory'").SingleAsync());
            var domain = db.Model.GetEntityTypes().Where(e => e.ClrType.Namespace == typeof(Order).Namespace);
            Assert.Equal(22, domain.Count());
            Assert.All(domain.SelectMany(e => e.GetForeignKeys()), fk =>
            {
                Assert.Equal(DeleteBehavior.NoAction, fk.DeleteBehavior);
                Assert.DoesNotContain(fk.Properties, p => p.IsShadowProperty());
            });
        }

        [Fact]
        public async Task LegacyIdentityUpgrade_PreservesUserAndBackfillsWithoutInventedNames()
        {
            await using var database = await SqlTestDatabase.CreateAsync(migrate: false);
            await using var db = database.Context();
            await db.GetService<IMigrator>().MigrateAsync(LegacyMigration);
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO AspNetUsers (Id, UserName, NormalizedUserName, Email, NormalizedEmail,
                    EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount, PasswordHash)
                VALUES (N'legacy-test', N'legacy@example.com', N'LEGACY@EXAMPLE.COM', N'legacy@example.com', N'LEGACY@EXAMPLE.COM',
                    1, 0, 0, 0, 0, N'preserved-test-hash')
                """);
            await db.Database.MigrateAsync();
            var user = await db.Users.SingleAsync();
            Assert.Equal("legacy-test", user.Id);
            Assert.Equal("preserved-test-hash", user.PasswordHash);
            Assert.True(user.EmailConfirmed);
            Assert.True(user.IsActive);
            Assert.Equal("", user.FirstName);
            Assert.Equal("", user.LastName);
            Assert.True(user.CreatedAtUtc > DateTime.UtcNow.AddMinutes(-5));
        }

        [Fact]
        public async Task DuplicateLegacyEmails_StopUpgradeWithDiagnosticWithoutDeletingUsers()
        {
            await using var database = await SqlTestDatabase.CreateAsync(false);
            await using var db = database.Context();
            await db.GetService<IMigrator>().MigrateAsync(LegacyMigration);
            foreach (var id in new[] { "duplicate-1", "duplicate-2" })
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO AspNetUsers (Id, Email, NormalizedEmail, EmailConfirmed, PhoneNumberConfirmed,
                        TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
                    VALUES ({id}, N'duplicate@example.com', N'DUPLICATE@EXAMPLE.COM', 0, 0, 0, 0, 0)
                    """);
            var exception = await Assert.ThrowsAsync<SqlException>(() => db.Database.MigrateAsync());
            Assert.Equal(51000, exception.Number);
            Assert.Contains("Duplicate nonempty NormalizedEmail", exception.Message);
            Assert.Equal(2, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM AspNetUsers").SingleAsync());
            Assert.Single(await db.Database.GetAppliedMigrationsAsync());
        }


        [Fact]
        public async Task ReferenceAndDemoSeeding_IsIdempotentAndNoPasswordMeansNoDemoUsers()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using (var services = database.Services())
            await using (var scope = services.CreateAsyncScope())
            {
                await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync(true, null);
            }
            await using var db = database.Context();
            Assert.Empty(await db.Users.ToListAsync());
            Assert.Equal(24, await db.DeliveryAreas.CountAsync());
            Assert.Equal(4, await db.Roles.CountAsync());
            await SeedAsync(database);
            var projections = await PreparatoryUpgradeTests.ReadProjectionsAsync(db);
            var before = await PreparatoryUpgradeTests.CaptureAsync(db, projections);
            await SeedAsync(database);
            Assert.Equal(before, await PreparatoryUpgradeTests.CaptureAsync(db, projections));
            Assert.Equal(5, await db.Users.CountAsync());
            Assert.Equal(2, await db.Restaurants.CountAsync());
            Assert.Equal(2, await db.Restaurants.Select(r => r.OwnerId).Distinct().CountAsync());
        }

        [Theory]
        [InlineData("OwnerUnique", 2601, "IX_Restaurant_OwnerId")]
        [InlineData("RestaurantSlug", 2601, "IX_Restaurant_Slug")]
        [InlineData("CategoryUnique", 2601, "IX_MenuCategory_RestaurantId_NormalizedName")]
        [InlineData("DayUnique", 2601, "IX_RestaurantWorkingPeriod_RestaurantId_DayOfWeek")]
        [InlineData("Email", 2601, "EmailIndex")]
        [InlineData("ForeignKey", 547, "FK_CartItem_Dish_DishId")]
        [InlineData("CartQuantity", 547, "CK_CartItem_Quantity")]
        [InlineData("DishPrice", 547, "CK_Dish_Price")]
        [InlineData("DishPortion", 547, "CK_Dish_PortionText")]
        [InlineData("Fee", 547, "CK_Restaurant_DeliveryFee")]
        [InlineData("WorkingPeriod", 547, "CK_RestaurantWorkingPeriod_Period")]
        [InlineData("OrderTotal", 547, "CK_Order_Amounts")]
        [InlineData("OrderItemTotal", 547, "CK_OrderItem_Amounts")]
        [InlineData("EnumDomain", 547, "CK_Restaurant_ApprovalStatus")]
        [InlineData("PaymentUnique", 2601, "IX_Payment_OrderId")]
        [InlineData("PaymentAmount", 547, "CK_Payment_Amount")]
        [InlineData("OrderNumber", 2601, "IX_Order_OrderNumber")]
        [InlineData("CheckoutToken", 2601, "IX_Order_CheckoutToken")]
        [InlineData("AssignmentReleaseTime", 547, "CK_DeliveryAssignmentHistory_Release")]
        public async Task SqlServer_RejectsInvalidData(string scenario, int error, string expected)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SeedAsync(database);
            await using var db = database.Context();
            var restaurant = await db.Restaurants.FirstAsync();
            var dish = await db.Dishes.FirstAsync();
            var order = await AddOrderAsync(db);
            switch (scenario)
            {
                case "OwnerUnique":
                    db.Add(new Restaurant
                    {
                        OwnerId = restaurant.OwnerId,
                        DeliveryAreaId = restaurant.DeliveryAreaId,
                        Name = "Other",
                        Slug = "other",
                        Description = "Other restaurant",
                        Address = "Test",
                        PhoneNumber = "000"
                    });
                    break;
                case "RestaurantSlug":
                    var owner = new ApplicationUser(); db.Add(owner);
                    db.Add(new Restaurant
                    {
                        Owner = owner,
                        DeliveryAreaId = restaurant.DeliveryAreaId,
                        Name = "Other",
                        Slug = restaurant.Slug,
                        Description = "Other restaurant",
                        Address = "Test",
                        PhoneNumber = "000"
                    });
                    break;
                case "CategoryUnique":
                    var category = await db.MenuCategories.FirstAsync();
                    db.Add(new MenuCategory { RestaurantId = category.RestaurantId, Name = "Other", NormalizedName = category.NormalizedName }); break;
                case "DayUnique":
                    var period = await db.RestaurantWorkingPeriods.FirstAsync();
                    db.Add(new RestaurantWorkingPeriod
                    {
                        RestaurantId = period.RestaurantId,
                        DayOfWeek = period.DayOfWeek,
                        OpensAt = new TimeOnly(9, 0),
                        ClosesAt = new TimeOnly(18, 0)
                    }); break;
                case "Email": db.Add(new ApplicationUser { NormalizedEmail = "CUSTOMER@EXAMPLE.COM" }); break;
                case "ForeignKey": db.Add(new CartItem { CartId = (await db.Carts.FirstAsync()).Id, DishId = int.MaxValue, Quantity = 1 }); break;
                case "CartQuantity": db.Add(new CartItem { CartId = (await db.Carts.FirstAsync()).Id, DishId = dish.Id, Quantity = 100 }); break;
                case "DishPrice": dish.Price = 0m; break;
                case "DishPortion": dish.PortionText = "   "; break;
                case "Fee": restaurant.DeliveryFee = 100m; break;
                case "WorkingPeriod": (await db.RestaurantWorkingPeriods.FirstAsync()).ClosesAt = new TimeOnly(9, 0); break;
                case "OrderTotal": order.TotalAmount += 1m; break;
                case "OrderItemTotal": (await db.OrderItems.SingleAsync(i => i.OrderId == order.Id)).LineTotal += 1m; break;
                case "EnumDomain": restaurant.ApprovalStatus = (ApprovalStatus)3; break;
                case "PaymentUnique": db.Add(new Payment { OrderId = order.Id, Amount = order.TotalAmount }); break;
                case "PaymentAmount": (await db.Payments.SingleAsync(p => p.OrderId == order.Id)).Amount = -1m; break;
                case "OrderNumber": (await AddOrderAsync(db)).OrderNumber = order.OrderNumber; break;
                case "CheckoutToken": (await AddOrderAsync(db)).CheckoutToken = order.CheckoutToken; break;
                case "AssignmentReleaseTime":
                    var delivery = new Delivery { OrderId = order.Id, DeliveryAreaId = restaurant.DeliveryAreaId };
                    db.Add(new DeliveryAssignmentHistory
                    {
                        Delivery = delivery,
                        CourierId = "dishdrop-demo-courier",
                        AssignedAtUtc = DateTime.UtcNow,
                        ReleasedAtUtc = DateTime.UtcNow.AddMinutes(-1)
                    }); break;
            }
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            var sql = Assert.IsType<SqlException>(exception.InnerException);
            Assert.Equal(error, sql.Number);
            Assert.Contains(expected, sql.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SnapshotsAndRowversion_ArePreservedAndStaleWritesRejected()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SeedAsync(database);
            await using var first = database.Context();
            var order = await AddOrderAsync(first);
            var restaurant = await first.Restaurants.FirstAsync();
            var snapshot = order.RestaurantNameSnapshot;
            var token = restaurant.RowVersion.ToArray();
            await using var stale = database.Context();
            var old = await stale.Restaurants.FindAsync(restaurant.Id);
            restaurant.Name = "Edited name";
            await first.SaveChangesAsync();
            Assert.False(token.SequenceEqual(restaurant.RowVersion));
            old!.Name = "Stale name";
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => stale.SaveChangesAsync());
            await first.Entry(order).ReloadAsync();
            Assert.Equal(snapshot, order.RestaurantNameSnapshot);
            await using var deletion = database.Context();
            deletion.Remove((await deletion.Restaurants.FindAsync(restaurant.Id))!);
            var error = await Assert.ThrowsAsync<DbUpdateException>(() => deletion.SaveChangesAsync());
            Assert.Equal(547, Assert.IsType<SqlException>(error.InnerException).Number);
        }

        [Fact]
        public async Task ActiveCourierAndOpenAssignmentUniqueness_RemainEnforced()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SeedAsync(database);
            await using var db = database.Context();
            var first = await AddOrderAsync(db);
            var second = await AddOrderAsync(db);
            var area = (await db.DeliveryAreas.FirstAsync()).Id;
            var delivery = new Delivery
            {
                OrderId = first.Id,
                DeliveryAreaId = area,
                CourierId = "dishdrop-demo-courier",
                Status = DeliveryStatus.Assigned
            };
            db.Add(delivery); await db.SaveChangesAsync();
            var another = new Delivery
            {
                OrderId = second.Id,
                DeliveryAreaId = area,
                CourierId = "dishdrop-demo-courier",
                Status = DeliveryStatus.PickedUp
            };
            db.Add(another);
            var error = Assert.IsType<SqlException>((await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync())).InnerException);
            Assert.Equal(2601, error.Number); Assert.Contains("IX_Delivery_CourierId", error.Message);
            db.Entry(another).State = EntityState.Detached;
            db.Add(new DeliveryAssignmentHistory { DeliveryId = delivery.Id, CourierId = "dishdrop-demo-courier", AssignedAtUtc = DateTime.UtcNow });
            await db.SaveChangesAsync();
            db.Add(new DeliveryAssignmentHistory { DeliveryId = delivery.Id, CourierId = "dishdrop-demo-courier", AssignedAtUtc = DateTime.UtcNow });
            error = Assert.IsType<SqlException>((await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync())).InnerException);
            Assert.Equal(2601, error.Number); Assert.Contains("IX_DeliveryAssignmentHistory_DeliveryId", error.Message);
        }

        [Fact]
        public async Task EmptyLegacyEmailsMultipleAddressesAnd450CharacterCourierLinksRemainSupported()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SeedAsync(database);
            await using var db = database.Context();
            var area = (await db.DeliveryAreas.FirstAsync()).Id;
            for (var i = 0; i < 2; i++)
            {
                db.Add(new ApplicationUser { NormalizedEmail = "" });
                db.Add(new ApplicationUser { NormalizedEmail = null });
                db.Add(new CustomerAddress { UserId = "dishdrop-demo-customer", DeliveryAreaId = area, StreetAddress = "Synthetic address" });
            }
            var user = new ApplicationUser { Id = new string('u', 450) };
            var courier = new CourierProfile { User = user, UserId = user.Id };
            db.Add(new CourierDeliveryArea { Courier = courier, CourierId = user.Id, DeliveryAreaId = area });
            await db.SaveChangesAsync();
            Assert.Equal(3, await db.CustomerAddresses.CountAsync());
            Assert.True(await db.CourierDeliveryAreas.AnyAsync(c => c.CourierId == user.Id));
        }

        internal static async Task<Order> AddOrderAsync(ApplicationDbContext db)
        {
            var dish = await db.Dishes.Include(d => d.MenuCategory).ThenInclude(c => c.Restaurant).FirstAsync();
            var restaurant = dish.MenuCategory.Restaurant;
            var order = new Order
            {
                OrderNumber = Guid.NewGuid().ToString("N"),
                CustomerId = "dishdrop-demo-customer",
                RestaurantId = restaurant.Id,
                Subtotal = 9m,
                DeliveryFee = 2.5m,
                TotalAmount = 11.5m,
                CheckoutToken = Guid.NewGuid(),
                CheckoutRequestHash = new string('a', 64),
                RestaurantNameSnapshot = restaurant.Name,
                PickupCitySnapshot = "София",
                PickupAddressSnapshot = restaurant.Address,
                PickupPhoneSnapshot = restaurant.PhoneNumber
            };
            db.Add(order);
            db.Add(new OrderDeliveryAddress
            {
                Order = order,
                DeliveryAreaId = restaurant.DeliveryAreaId,
                RecipientName = "Synthetic Customer",
                PhoneNumber = "000",
                CityName = "София",
                AreaName = "Средец",
                StreetAddress = "Synthetic snapshot"
            });
            db.Add(new OrderItem { Order = order, DishId = dish.Id, DishName = dish.Name, UnitPrice = 9m, Quantity = 1, LineTotal = 9m });
            db.Add(new Payment { Order = order, Amount = 11.5m });
            db.Add(new OrderStatusHistory { Order = order, ToStatus = OrderStatus.New, Reason = "Synthetic fixture", ChangedAtUtc = DateTime.UtcNow });
            await db.SaveChangesAsync();
            return order;
        }
    }
}
