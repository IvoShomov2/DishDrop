using System.Globalization;
using DishDrop.Data;
using DishDrop.Data.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class RestaurantDeliveryFeeExpandTests
    {
        private const string PreviousMigration = "20261205125517_ExpandRestaurantOwner";

        [Fact]
        public async Task UpgradeFromOwnerExpansion_PreservesExistingDataAndDoesNotInferRestaurantFees()
        {
            await using var database = await SqlTestDatabase.CreateAsync(migrate: false);
            await using var db = database.Context();
            await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO AspNetUsers
                    (Id, FirstName, LastName, EmailConfirmed, PhoneNumberConfirmed,
                     TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
                VALUES (N'existing-owner', N'Existing', N'Owner', 0, 0, 0, 0, 0);

                INSERT INTO City (Name, NormalizedName, IsActive)
                VALUES (N'Existing city', N'EXISTING CITY', 1);
                DECLARE @cityId int = CONVERT(int, SCOPE_IDENTITY());

                INSERT INTO DeliveryArea (CityId, Name, NormalizedName, IsActive)
                VALUES (@cityId, N'First area', N'FIRST AREA', 1);
                DECLARE @firstAreaId int = CONVERT(int, SCOPE_IDENTITY());
                INSERT INTO DeliveryArea (CityId, Name, NormalizedName, IsActive)
                VALUES (@cityId, N'Second area', N'SECOND AREA', 1);
                DECLARE @secondAreaId int = CONVERT(int, SCOPE_IDENTITY());

                INSERT INTO Restaurant
                    (CityId, OwnerId, Name, Slug, Description, Address, PhoneNumber, ApprovalStatus,
                     IsActive, IsAcceptingOrders, MinimumOrderAmount, EstimatedPreparationMinutes, CreatedAtUtc)
                VALUES
                    (@cityId, N'existing-owner', N'First restaurant', N'first-existing', N'First description',
                     N'First address', N'000', 1, 1, 1, 8.00, 25, '2026-01-01T10:00:00'),
                    (@cityId, N'existing-owner', N'Second restaurant', N'second-existing', N'Second description',
                     N'Second address', N'111', 0, 1, 0, 12.50, 30, '2026-01-02T11:00:00');

                INSERT INTO RestaurantStaff (RestaurantId, UserId, StaffRole, IsActive, CreatedAtUtc)
                SELECT Id, N'existing-owner', 0, 1, '2026-01-03T12:00:00' FROM Restaurant;

                INSERT INTO RestaurantDeliveryArea (RestaurantId, DeliveryAreaId, DeliveryFee, IsActive)
                SELECT Id, @firstAreaId, CASE WHEN Slug = N'first-existing' THEN 0.00 ELSE 7.75 END, 1
                FROM Restaurant;
                INSERT INTO RestaurantDeliveryArea (RestaurantId, DeliveryAreaId, DeliveryFee, IsActive)
                SELECT Id, @secondAreaId, CASE WHEN Slug = N'first-existing' THEN 2.50 ELSE 99.99 END, 0
                FROM Restaurant;
                """);
            var before = await CaptureExistingRowsAsync(db);

            await db.GetService<IMigrator>().MigrateAsync("20261205131444_ExpandRestaurantDeliveryFee");

            Assert.Equal(before, await CaptureExistingRowsAsync(db));
            Assert.Equal(4, (await db.Database.GetAppliedMigrationsAsync()).Count());
            Assert.False(db.Database.HasPendingModelChanges());
            Assert.Equal(2, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM Restaurant WHERE DeliveryFee IS NULL").SingleAsync());
            Assert.Equal(new[] { 0m, 2.50m, 7.75m, 99.99m },
                await db.Database.SqlQueryRaw<decimal>("SELECT DeliveryFee AS [Value] FROM RestaurantDeliveryArea ORDER BY DeliveryFee").ToArrayAsync());

            Assert.Equal(18, await db.Database.SqlQueryRaw<int>("""
                SELECT CONVERT(int, [precision]) AS [Value] FROM sys.columns
                WHERE object_id = OBJECT_ID(N'Restaurant') AND name = N'DeliveryFee'
                """).SingleAsync());
            Assert.Equal(2, await db.Database.SqlQueryRaw<int>("""
                SELECT CONVERT(int, [scale]) AS [Value] FROM sys.columns
                WHERE object_id = OBJECT_ID(N'Restaurant') AND name = N'DeliveryFee'
                """).SingleAsync());
            Assert.Equal(1, await db.Database.SqlQueryRaw<int>("""
                SELECT CONVERT(int, is_nullable) AS [Value] FROM sys.columns
                WHERE object_id = OBJECT_ID(N'Restaurant') AND name = N'DeliveryFee'
                """).SingleAsync());
            Assert.Equal(0, await db.Database.SqlQueryRaw<int>("""
                SELECT default_object_id AS [Value] FROM sys.columns
                WHERE object_id = OBJECT_ID(N'Restaurant') AND name = N'DeliveryFee'
                """).SingleAsync());
        }

        [Theory]
        [InlineData("0")]
        [InlineData("2.50")]
        [InlineData("99.99")]
        public async Task ValidRestaurantFees_AreAccepted(string? value)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            var fee = value is null ? (decimal?)null : decimal.Parse(value, CultureInfo.InvariantCulture);
            await using (var db = database.Context())
            {
                db.Restaurants.Add(CreateRestaurant(fee));
                await db.SaveChangesAsync();
            }

            await using var read = database.Context();
            Assert.Equal(fee, (await read.Restaurants.SingleAsync()).DeliveryFee);
        }

        [Theory]
        [InlineData("-0.01")]
        [InlineData("100.00")]
        public async Task OutOfRangeRestaurantFees_AreRejectedByExactDeliveryFeeCheck(string value)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var db = database.Context();
            var restaurant = CreateRestaurant(null);
            db.Restaurants.Add(restaurant);
            await db.SaveChangesAsync();
            restaurant.DeliveryFee = decimal.Parse(value, CultureInfo.InvariantCulture);

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

            var sql = Assert.IsType<SqlException>(exception.InnerException);
            Assert.Equal(547, sql.Number);
            Assert.Contains("CK_Restaurant_DeliveryFee", sql.Message, StringComparison.Ordinal);
            await using var read = database.Context();
            Assert.Equal(0m, (await read.Restaurants.SingleAsync()).DeliveryFee);
        }

        private static Restaurant CreateRestaurant(decimal? fee)
        {
            return new Restaurant
            {
                Owner = new ApplicationUser(),
                DeliveryArea = new DeliveryArea { Name = "Test area", NormalizedName = "TEST AREA" },
                Name = "Test restaurant",
                Slug = "test-restaurant",
                Description = "Test description",
                Address = "Test address",
                PhoneNumber = "000",
                DeliveryFee = fee ?? 0m
            };
        }

        private static async Task<string[]> CaptureExistingRowsAsync(ApplicationDbContext db)
        {
            // Compare every fixture table and every old column, including rowversion,
            // ownership, minimum amounts, and both active and inactive area fees.
            var rows = new List<string>();
            foreach (var query in new[]
            {
                "SELECT (SELECT [AccessFailedCount], [ConcurrencyStamp], [CreatedAtUtc], [Email], [EmailConfirmed], [FirstName], [Id], [IsActive], [LastName], [LockoutEnabled], [LockoutEnd], [NormalizedEmail], [NormalizedUserName], [PasswordHash], [PhoneNumber], [PhoneNumberConfirmed], [SecurityStamp], [TwoFactorEnabled], [UserName] FROM AspNetUsers ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]",
                "SELECT (SELECT * FROM City ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]",
                "SELECT (SELECT * FROM DeliveryArea ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]",
                "SELECT (SELECT * FROM RestaurantStaff ORDER BY RestaurantId, UserId FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]",
                "SELECT (SELECT * FROM RestaurantDeliveryArea ORDER BY RestaurantId, DeliveryAreaId FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]"
            })
            {
                rows.Add(await db.Database.SqlQueryRaw<string>(query).SingleAsync());
            }
            rows.Add(await db.Database.SqlQueryRaw<string>("""
                SELECT (SELECT Id, CityId, OwnerId, Name, Slug, Description, Address, PhoneNumber,
                    ImagePath, ApprovalStatus, IsActive, IsAcceptingOrders, MinimumOrderAmount,
                    EstimatedPreparationMinutes, CreatedAtUtc, RowVersion
                    FROM Restaurant ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]
                """).SingleAsync());
            return rows.ToArray();
        }
    }
}
