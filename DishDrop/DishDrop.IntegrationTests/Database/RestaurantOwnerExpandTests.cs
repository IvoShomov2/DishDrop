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
    public class RestaurantOwnerExpandTests
    {
        private const string PreviousMigration = "20261114175432_AddInitialBusinessSchema";
        private const string OwnerForeignKey = "FK_Restaurant_AspNetUsers_OwnerId";

        [Fact]
        public async Task ExistingSchema_UpgradePreservesUsersRestaurantsAndStaffWithoutChoosingOwners()
        {
            await using var database = await SqlTestDatabase.CreateAsync(migrate: false);
            await using var db = database.Context();
            await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO AspNetUsers
                    (Id, FirstName, LastName, UserName, NormalizedUserName, Email, NormalizedEmail,
                     EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
                VALUES
                    (N'existing-owner', N'Existing', N'Owner', N'owner@example.com', N'OWNER@EXAMPLE.COM',
                     N'owner@example.com', N'OWNER@EXAMPLE.COM', 0, 0, 0, 0, 0),
                    (N'existing-employee', N'Existing', N'Employee', N'employee@example.com', N'EMPLOYEE@EXAMPLE.COM',
                     N'employee@example.com', N'EMPLOYEE@EXAMPLE.COM', 0, 0, 0, 0, 0);

                INSERT INTO City (Name, NormalizedName, IsActive)
                VALUES (N'Existing city', N'EXISTING CITY', 1);
                DECLARE @cityId int = CONVERT(int, SCOPE_IDENTITY());

                INSERT INTO Restaurant
                    (CityId, Name, Slug, Description, Address, PhoneNumber, ApprovalStatus,
                     IsActive, IsAcceptingOrders, MinimumOrderAmount, EstimatedPreparationMinutes, CreatedAtUtc)
                VALUES
                    (@cityId, N'First restaurant', N'first-existing', N'Preserved description', N'First address',
                     N'000', 1, 1, 1, 8.00, 25, '2026-01-01T10:00:00'),
                    (@cityId, N'Second restaurant', N'second-existing', N'Another description', N'Second address',
                     N'111', 0, 1, 0, 12.50, 30, '2026-01-02T11:00:00');

                INSERT INTO RestaurantStaff (RestaurantId, UserId, StaffRole, IsActive, CreatedAtUtc)
                SELECT Id, N'existing-owner', 0, 1, '2026-01-03T12:00:00' FROM Restaurant;
                INSERT INTO RestaurantStaff (RestaurantId, UserId, StaffRole, IsActive, CreatedAtUtc)
                SELECT Id, N'existing-employee', 1, 1, '2026-01-04T13:00:00' FROM Restaurant;
                """);
            var before = await CaptureExistingRowsAsync(db);

            await db.GetService<IMigrator>().MigrateAsync("20261205125517_ExpandRestaurantOwner");

            Assert.Equal(before, await CaptureExistingRowsAsync(db));
            Assert.Equal(3, (await db.Database.GetAppliedMigrationsAsync()).Count());
            Assert.False(db.Database.HasPendingModelChanges());
            Assert.Equal(2, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM AspNetUsers").SingleAsync());
            Assert.Equal(4, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM RestaurantStaff").SingleAsync());
            Assert.Equal(2, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM Restaurant WHERE OwnerId IS NULL").SingleAsync());
            // Historical expand allowed repeats; final uniqueness is tested separately.
            await db.Database.ExecuteSqlRawAsync("UPDATE Restaurant SET OwnerId=N'existing-owner'");
            Assert.Equal(2, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM Restaurant WHERE OwnerId=N'existing-owner'").SingleAsync());
        }

        [Fact]
        public async Task FinalOwner_Supports450CharacterKeyAndOneToOneRoundTrip()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using (var db = database.Context())
            {
                db.Add(CreateRestaurant(new string('o', 450)));
                await db.SaveChangesAsync();
            }
            await using var read = database.Context();
            var owner = await read.Users.Include(u => u.OwnedRestaurant).SingleAsync();
            Assert.Equal(450, owner.Id.Length);
            Assert.NotNull(owner.OwnedRestaurant);
            Assert.Same(owner, owner.OwnedRestaurant.Owner);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task OwnerForeignKey_RejectsMissingReferenceOrUntrackedParentDeletion(bool delete)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using (var db = database.Context())
            {
                var restaurant = CreateRestaurant("owner");
                db.Add(restaurant); await db.SaveChangesAsync();
                if (!delete)
                {
                    restaurant.OwnerId = "missing-owner";
                    var error = Assert.IsType<SqlException>((await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync())).InnerException);
                    Assert.Equal(547, error.Number); Assert.Contains(OwnerForeignKey, error.Message); return;
                }
            }
            await using var deletion = database.Context();
            deletion.Remove(await deletion.Users.SingleAsync());
            var sql = Assert.IsType<SqlException>((await Assert.ThrowsAsync<DbUpdateException>(() => deletion.SaveChangesAsync())).InnerException);
            Assert.Equal(547, sql.Number); Assert.Contains(OwnerForeignKey, sql.Message);
        }

        private static Restaurant CreateRestaurant(string ownerId)
        {
            return new Restaurant
            {
                Owner = new ApplicationUser { Id = ownerId },
                DeliveryArea = new DeliveryArea { Name = "Synthetic", NormalizedName = "SYNTHETIC" },
                Name = "Synthetic restaurant",
                Slug = "synthetic",
                Description = "Synthetic description",
                Address = "Synthetic",
                PhoneNumber = "000"
            };
        }

        private static async Task<string[]> CaptureExistingRowsAsync(ApplicationDbContext db)
        {
            // Project the original Restaurant columns on both sides of the migration;
            // include rowversion and all user/staff values, but not the new OwnerId.
            var users = await db.Database.SqlQueryRaw<string>("""
                SELECT (SELECT [AccessFailedCount], [ConcurrencyStamp], [CreatedAtUtc], [Email], [EmailConfirmed], [FirstName], [Id], [IsActive], [LastName], [LockoutEnabled], [LockoutEnd], [NormalizedEmail], [NormalizedUserName], [PasswordHash], [PhoneNumber], [PhoneNumberConfirmed], [SecurityStamp], [TwoFactorEnabled], [UserName] FROM AspNetUsers ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]
                """).SingleAsync();
            var restaurants = await db.Database.SqlQueryRaw<string>("""
                SELECT (SELECT Id, CityId, Name, Slug, Description, Address, PhoneNumber, ImagePath,
                    ApprovalStatus, IsActive, IsAcceptingOrders, MinimumOrderAmount,
                    EstimatedPreparationMinutes, CreatedAtUtc, RowVersion
                    FROM Restaurant ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]
                """).SingleAsync();
            var staff = await db.Database.SqlQueryRaw<string>("""
                SELECT (SELECT * FROM RestaurantStaff ORDER BY RestaurantId, UserId
                    FOR JSON PATH, INCLUDE_NULL_VALUES) AS [Value]
                """).SingleAsync();
            return new[] { users, restaurants, staff };
        }
    }
}
