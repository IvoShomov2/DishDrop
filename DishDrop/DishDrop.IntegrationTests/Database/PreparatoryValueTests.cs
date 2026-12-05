using System.Globalization;
using DishDrop.Data.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class PreparatoryValueTests
    {
        [Theory]
        [InlineData("Price", null, true)]
        [InlineData("Price", "0.01", true)]
        [InlineData("Price", "2.50", true)]
        [InlineData("Price", "999.99", true)]
        [InlineData("Price", "0", false)]
        [InlineData("Price", "-0.01", false)]
        [InlineData("Price", "1000", false)]
        [InlineData("PortionText", null, true)]
        [InlineData("PortionText", "x", true)]
        [InlineData("PortionText", "", false)]
        [InlineData("PortionText", "   ", false)]
        public async Task DishValues_EnforceOnlyTheIntendedCheck(string property, string? value, bool valid)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await PreparatoryForeignKeyTests.SeedAsync(database);
            await using var db = database.Context();
            var dish = await db.Dishes.FirstAsync();
            Assert.Null(dish.Price);
            Assert.Null(dish.PortionText);
            db.Entry(dish).Property(property).CurrentValue = property == "Price" && value != null
                ? decimal.Parse(value, CultureInfo.InvariantCulture) : value;
            if (valid)
            {
                await db.SaveChangesAsync();
                await db.Entry(dish).ReloadAsync();
                Assert.Equal(property == "Price" && value != null
                    ? (object)decimal.Parse(value, CultureInfo.InvariantCulture) : value,
                    db.Entry(dish).Property(property).CurrentValue);
            }
            else
            {
                AssertCheck(await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()), "CK_Dish_" + property);
            }
        }

        [Theory]
        [InlineData(50, true)]
        [InlineData(51, false)]
        public async Task PortionLength_UsesTheDeclaredSqlLimit(int length, bool valid)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await PreparatoryForeignKeyTests.SeedAsync(database);
            await using var db = database.Context();
            var dish = await db.Dishes.FirstAsync();
            dish.PortionText = new string('x', length);
            if (valid)
            {
                await db.SaveChangesAsync();
                await db.Entry(dish).ReloadAsync();
                Assert.Equal(length, dish.PortionText!.Length);
            }
            else
            {
                var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                var sql = Assert.IsType<SqlException>(exception.InnerException);
                Assert.Contains(sql.Number, new[] { 2628, 8152 });
            }
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData("0.01", true)]
        [InlineData("1000.00", true)]
        [InlineData("9999999999999999.99", true)]
        [InlineData("0", false)]
        [InlineData("-0.01", false)]
        public async Task HistoricalUnitPrice_HasNoLivePriceMaximum(string? value, bool valid)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await PreparatoryForeignKeyTests.SeedAsync(database);
            await using var db = database.Context();
            var order = await DatabaseSchemaTests.AddOrderAsync(db);
            var item = await db.OrderItems.SingleAsync(i => i.OrderId == order.Id);
            Assert.Null(item.DishId);
            Assert.Null(item.UnitPrice);
            var original = (item.BaseUnitPrice, item.OptionsUnitPrice, item.LineTotal, item.Quantity);
            item.UnitPrice = value == null ? null : decimal.Parse(value, CultureInfo.InvariantCulture);
            if (valid)
            {
                await db.SaveChangesAsync();
                await db.Entry(item).ReloadAsync();
                Assert.Equal(value == null ? (decimal?)null : decimal.Parse(value, CultureInfo.InvariantCulture), item.UnitPrice);
                Assert.Equal(original, (item.BaseUnitPrice, item.OptionsUnitPrice, item.LineTotal, item.Quantity));
            }
            else
            {
                AssertCheck(await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()), "CK_OrderItem_UnitPrice");
            }
        }

        [Theory]
        [InlineData(false, null)]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, null)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task PreparatoryFlags_AcceptAllNullableBitStatesWithoutSeederInference(bool courier, bool? value)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await PreparatoryForeignKeyTests.SeedAsync(database);
            await using var db = database.Context();
            Assert.All(await db.Users.ToListAsync(), u => Assert.Null(u.IsBlockPending));
            Assert.All(await db.CourierProfiles.ToListAsync(), p => Assert.Null(p.IsActive));
            if (courier)
            {
                var profile = await db.CourierProfiles.FirstAsync();
                var original = (profile.ApprovalStatus, profile.IsAvailable);
                profile.IsActive = value;
                await db.SaveChangesAsync();
                await db.Entry(profile).ReloadAsync();
                Assert.Equal(value, profile.IsActive);
                Assert.Equal(original, (profile.ApprovalStatus, profile.IsAvailable));
            }
            else
            {
                var user = await db.Users.FirstAsync();
                var active = user.IsActive;
                user.IsBlockPending = value;
                await db.SaveChangesAsync();
                await db.Entry(user).ReloadAsync();
                Assert.Equal(value, user.IsBlockPending);
                Assert.Equal(active, user.IsActive);
            }
        }

        [Theory]
        [InlineData(false, false, false, true)]
        [InlineData(false, true, false, true)]
        [InlineData(true, false, false, false)]
        [InlineData(true, true, false, true)]
        [InlineData(false, false, true, true)]
        public async Task ReleaseActor_RequiresReleaseTimeButAllowsUnknownLegacyActors(
            bool releaseActor, bool releaseTime, bool claimActor, bool valid)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await PreparatoryForeignKeyTests.SeedAsync(database);
            await using var db = database.Context();
            var order = await DatabaseSchemaTests.AddOrderAsync(db);
            var delivery = new Delivery { OrderId = order.Id,
                DeliveryAreaId = (await db.DeliveryAreas.FirstAsync()).Id };
            db.Add(delivery);
            await db.SaveChangesAsync();
            var courier = (await db.CourierProfiles.FirstAsync()).UserId;
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var history = new DeliveryAssignmentHistory
            {
                DeliveryId = delivery.Id, CourierId = courier, AssignedAtUtc = now,
                ReleasedAtUtc = releaseTime ? now.AddMinutes(1) : null,
                AssignedByUserId = claimActor ? courier : null,
                ReleasedByUserId = releaseActor ? courier : null
            };
            db.Add(history);
            if (valid)
            {
                await db.SaveChangesAsync();
                await db.Entry(history).ReloadAsync();
                Assert.Equal(releaseActor ? courier : null, history.ReleasedByUserId);
                Assert.Equal(claimActor ? courier : null, history.AssignedByUserId);
                Assert.Equal(releaseTime ? now.AddMinutes(1) : (DateTime?)null, history.ReleasedAtUtc);
            }
            else
            {
                AssertCheck(await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()),
                    "CK_DeliveryAssignmentHistory_ReleaseActor");
            }
        }

        private static void AssertCheck(DbUpdateException exception, string expected)
        {
            var sql = Assert.IsType<SqlException>(exception.InnerException);
            Assert.Equal(547, sql.Number);
            Assert.Contains(expected, sql.Message, StringComparison.Ordinal);
        }
    }
}
