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
        [InlineData("Price", null, false)]
        [InlineData("Price", "0.01", true)]
        [InlineData("Price", "2.50", true)]
        [InlineData("Price", "999.99", true)]
        [InlineData("Price", "0", false)]
        [InlineData("Price", "-0.01", false)]
        [InlineData("Price", "1000", false)]
        [InlineData("PortionText", null, false)]
        [InlineData("PortionText", "x", true)]
        [InlineData("PortionText", "", false)]
        [InlineData("PortionText", "   ", false)]
        public async Task DishValues_EnforceOnlyTheIntendedCheck(string property, string? value, bool valid)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await PreparatoryForeignKeyTests.SeedAsync(database);
            await using var db = database.Context();
            var dish = await db.Dishes.FirstAsync();

            object? input = property == "Price" && value != null ? decimal.Parse(value, CultureInfo.InvariantCulture) : value;
            async Task WriteAsync()
            {
                // The two identifiers are fixed theory values; parameterize the actual input.
                Assert.Contains(property, new[] { "Price", "PortionText" });
                await db.Database.ExecuteSqlRawAsync(property == "Price" ? "UPDATE [Dish] SET [Price] = @value WHERE [Id] = @id" : "UPDATE [Dish] SET [PortionText] = @value WHERE [Id] = @id",
                    new SqlParameter("@value", input ?? DBNull.Value), new SqlParameter("@id", dish.Id));
            }
            if (valid)
            {
                await WriteAsync();
                await db.Entry(dish).ReloadAsync();
                Assert.Equal(input, db.Entry(dish).Property(property).CurrentValue);
            }
            else
            {
                var error = await Assert.ThrowsAsync<SqlException>(WriteAsync);
                Assert.Equal(value == null ? 515 : 547, error.Number);
                Assert.Contains(value == null ? property : "CK_Dish_" + property, error.Message);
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
        [InlineData(null, false)]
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
            if (value == null)
            {
                var error = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(
                    "UPDATE [OrderItem] SET [UnitPrice] = NULL WHERE [Id] = {0}", item.Id));
                Assert.Equal(515, error.Number); Assert.Contains("UnitPrice", error.Message); return;
            }
            item.UnitPrice = decimal.Parse(value, CultureInfo.InvariantCulture);
            item.LineTotal = valid ? item.UnitPrice * item.Quantity : item.LineTotal;
            if (valid)
            {
                await db.SaveChangesAsync();
                await db.Entry(item).ReloadAsync();
                Assert.Equal(value == null ? (decimal?)null : decimal.Parse(value, CultureInfo.InvariantCulture), item.UnitPrice);
                Assert.Equal(item.UnitPrice * item.Quantity, item.LineTotal);
            }
            else
            {
                AssertCheck(await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()), "CK_OrderItem_Amounts");
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task FinalFlags_HaveExplicitDefaultsAndPreserveChosenValues(bool value)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await PreparatoryForeignKeyTests.SeedAsync(database);
            await using var db = database.Context();
            Assert.All(await db.Users.ToListAsync(), u => Assert.False(u.IsBlockPending));
            Assert.All(await db.CourierProfiles.ToListAsync(), c => Assert.True(c.IsActive));
            var user = await db.Users.FirstAsync();
            var courier = await db.CourierProfiles.FirstAsync();
            user.IsBlockPending = value; courier.IsActive = value;
            await db.SaveChangesAsync(); await db.Entry(user).ReloadAsync(); await db.Entry(courier).ReloadAsync();
            Assert.Equal(value, user.IsBlockPending); Assert.Equal(value, courier.IsActive);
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
            var delivery = new Delivery
            {
                OrderId = order.Id,
                DeliveryAreaId = (await db.DeliveryAreas.FirstAsync()).Id
            };
            db.Add(delivery);
            await db.SaveChangesAsync();
            var courier = (await db.CourierProfiles.FirstAsync()).UserId;
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var history = new DeliveryAssignmentHistory
            {
                DeliveryId = delivery.Id,
                CourierId = courier,
                AssignedAtUtc = now,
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
