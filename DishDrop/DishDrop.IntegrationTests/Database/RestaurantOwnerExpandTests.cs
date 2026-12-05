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

            await db.Database.MigrateAsync();

            Assert.Equal(before, await CaptureExistingRowsAsync(db));
            Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
            Assert.False(db.Database.HasPendingModelChanges());
            Assert.Equal(2, await db.Users.CountAsync());
            Assert.Equal(4, await db.RestaurantStaff.CountAsync());
            var restaurants = await db.Restaurants.Include(r => r.Owner).ToListAsync();
            Assert.Equal(2, restaurants.Count);
            Assert.All(restaurants, restaurant =>
            {
                Assert.Null(restaurant.OwnerId);
                Assert.Null(restaurant.Owner);
            });
        }

        [Fact]
        public async Task NullableAndRepeatedOwners_AllowOriginal450CharacterUserKeyAndRoundTripNavigations()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            var ownerId = new string('o', 450);
            await using (var db = database.Context())
            {
                var city = new City { Name = "Test city", NormalizedName = "TEST CITY" };
                db.Users.Add(new ApplicationUser { Id = ownerId });
                db.Restaurants.AddRange(
                    CreateRestaurant(city, "unowned-first"),
                    CreateRestaurant(city, "unowned-second"),
                    CreateRestaurant(city, "owned-first", ownerId),
                    CreateRestaurant(city, "owned-second", ownerId));
                await db.SaveChangesAsync();
            }

            await using var read = database.Context();
            Assert.Equal(2, await read.Restaurants.CountAsync(r => r.OwnerId == null));
            Assert.Equal(2, await read.Restaurants.CountAsync(r => r.OwnerId == ownerId));
            Assert.False(await read.RestaurantStaff.AnyAsync());
            var owner = await read.Users.Include(u => u.OwnedRestaurants).SingleAsync();
            Assert.Equal(450, owner.Id.Length);
            Assert.Equal(2, owner.OwnedRestaurants.Count);
            Assert.All(owner.OwnedRestaurants, restaurant =>
            {
                Assert.Equal(ownerId, restaurant.OwnerId);
                Assert.Same(owner, restaurant.Owner);
            });
        }

        [Fact]
        public async Task NonexistentOwner_IsRejectedByOwnerForeignKey()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var db = database.Context();
            var city = new City { Name = "Test city", NormalizedName = "TEST CITY" };
            db.Cities.Add(city);
            await db.SaveChangesAsync();
            db.Restaurants.Add(CreateRestaurant(city, "missing-owner", "nonexistent-owner"));

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

            AssertOwnerForeignKeyViolation(exception);
            await using var read = database.Context();
            Assert.Empty(await read.Restaurants.ToListAsync());
            Assert.Empty(await read.RestaurantStaff.ToListAsync());
        }

        [Fact]
        public async Task ReferencedOwnerDeletion_IsRejectedIndependentlyOfStaffMembership()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            const string ownerId = "owner-without-staff-membership";
            await using (var db = database.Context())
            {
                var city = new City { Name = "Test city", NormalizedName = "TEST CITY" };
                db.Users.Add(new ApplicationUser { Id = ownerId });
                db.Restaurants.Add(CreateRestaurant(city, "owned-restaurant", ownerId));
                await db.SaveChangesAsync();
            }

            // A fresh context leaves dependents untracked, so only the database FK
            // can reject the deletion; there are no staff or other user references.
            await using (var db = database.Context())
            {
                Assert.False(await db.RestaurantStaff.AnyAsync());
                var owner = await db.Users.SingleAsync(u => u.Id == ownerId);
                db.Users.Remove(owner);

                var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

                AssertOwnerForeignKeyViolation(exception);
            }

            await using var read = database.Context();
            Assert.True(await read.Users.AnyAsync(u => u.Id == ownerId));
            Assert.Equal(ownerId, (await read.Restaurants.SingleAsync()).OwnerId);
        }

        private static Restaurant CreateRestaurant(City city, string slug, string? ownerId = null)
        {
            return new Restaurant
            {
                City = city,
                OwnerId = ownerId,
                Name = "Test restaurant",
                Slug = slug,
                Description = "Test description",
                Address = "Test address",
                PhoneNumber = "000",
                EstimatedPreparationMinutes = 1
            };
        }

        private static void AssertOwnerForeignKeyViolation(DbUpdateException exception)
        {
            var sql = Assert.IsType<SqlException>(exception.InnerException);
            Assert.Equal(547, sql.Number);
            Assert.Contains(OwnerForeignKey, sql.Message, StringComparison.Ordinal);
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
