using DishDrop.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class DemoSeedingSafetyTests
    {
        [Theory]
        [InlineData("demo-garden", true)]
        [InlineData("demo-garden", false)]
        [InlineData("demo-oven", true)]
        [InlineData("demo-oven", false)]
        public async Task ForeignSlugCollision_PreservesAllDataAndRollsBackEntireSeed(string slug, bool sameArea)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using (var db = database.Context())
            {
                var restaurant = new Restaurant
                {
                    Slug = slug,
                    Name = "Existing restaurant",
                    Description = "Existing description",
                    Address = "Synthetic address",
                    PhoneNumber = "000",
                    Owner = new ApplicationUser { Id = "foreign-owner" },
                    DeliveryArea = new DeliveryArea { Name = sameArea ? "Средец" : "Other", NormalizedName = sameArea ? "СРЕДЕЦ" : "OTHER" }
                };
                db.Add(new Dish
                {
                    MenuCategory = new MenuCategory { Restaurant = restaurant, Name = "Existing category", NormalizedName = "EXISTING" },
                    Name = "Existing dish",
                    Description = "Existing description",
                    Price = 17m,
                    PortionText = "1 бр."
                });
                await db.SaveChangesAsync();
            }
            var before = await CaptureAsync(database);
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseSchemaTests.SeedAsync(database));
            Assert.Contains(slug, error.Message);
            Assert.Contains("demo ownership and seed creation history", error.Message);
            Assert.Equal(before, await CaptureAsync(database));
            await using var read = database.Context();
            Assert.Equal("foreign-owner", (await read.Restaurants.SingleAsync()).OwnerId);
            Assert.Single(await read.Dishes.ToListAsync());
            Assert.Empty(await read.Users.Where(u => u.Id.StartsWith("dishdrop-demo-")).ToListAsync());
            Assert.Empty(await read.Roles.ToListAsync());
        }

        [Theory]
        [InlineData("WrongOwner")]
        [InlineData("MissingSeedHistory")]
        [InlineData("WrongOwnerIdentity")]
        public async Task IncompleteDemoProvenance_IsRejectedWithoutChanges(string scenario)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await DatabaseSchemaTests.SeedAsync(database);
            await using (var db = database.Context())
            {
                var restaurant = await db.Restaurants.Include(r => r.Owner).SingleAsync(r => r.Slug == "demo-garden");
                if (scenario == "WrongOwner")
                {
                    restaurant.Owner = new ApplicationUser { Id = "foreign-owner" };
                }
                else if (scenario == "MissingSeedHistory")
                {
                    (await db.RestaurantApprovalHistories.SingleAsync(h => h.RestaurantId == restaurant.Id)).Reason = "Not seed provenance";
                }
                else
                {
                    restaurant.Owner.NormalizedEmail = "OTHER@EXAMPLE.INVALID";
                }
                await db.SaveChangesAsync();
            }
            var before = await CaptureAsync(database);
            await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseSchemaTests.SeedAsync(database));
            Assert.Equal(before, await CaptureAsync(database));
        }

        [Theory]
        [InlineData("email")]
        [InlineData("reserved-id")]
        [InlineData("roles")]
        public async Task AccountCollisions_RollBackReferenceAndDemoWrites(string scenario)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            if (scenario == "roles")
            {
                await DatabaseSchemaTests.SeedAsync(database);
                await using var db = database.Context();
                var admin = await db.Users.SingleAsync(u => u.Id == "dishdrop-demo-admin");
                db.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string>
                {
                    UserId = admin.Id,
                    RoleId = (await db.Roles.SingleAsync(r => r.Name == "Customer")).Id
                });
                await db.SaveChangesAsync();
            }
            else
            {
                await using var db = database.Context();
                db.Add(new ApplicationUser
                {
                    Id = scenario == "reserved-id" ? "dishdrop-demo-garden-owner" : "foreign",
                    UserName = "garden-owner@example.com",
                    NormalizedUserName = "GARDEN-OWNER@EXAMPLE.COM",
                    Email = "garden-owner@example.com",
                    NormalizedEmail = "GARDEN-OWNER@EXAMPLE.COM"
                });
                await db.SaveChangesAsync();
            }
            var before = await CaptureAsync(database);
            await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseSchemaTests.SeedAsync(database));
            Assert.Equal(before, await CaptureAsync(database));
        }

        [Fact]
        public async Task VerifiedDemoRepeat_PreservesCatalogEditsPasswordsAndRolePolicy()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await DatabaseSchemaTests.SeedAsync(database);
            await using (var db = database.Context())
            {
                (await db.Restaurants.FirstAsync()).Name = "Edited display name";
                var dish = await db.Dishes.FirstAsync(); dish.Price = 17m; dish.PortionText = "Edited portion";
                await db.SaveChangesAsync();
            }
            var before = await CaptureAsync(database);
            await DatabaseSchemaTests.SeedAsync(database);
            Assert.Equal(before, await CaptureAsync(database));
            await using var read = database.Context();
            Assert.Equal(2, await read.Restaurants.Select(r => r.OwnerId).Distinct().CountAsync());
            var adminRole = (await read.Roles.SingleAsync(r => r.Name == "Admin")).Id;
            var adminId = (await read.UserRoles.SingleAsync(r => r.RoleId == adminRole)).UserId;
            Assert.Single(await read.UserRoles.Where(r => r.UserId == adminId).ToListAsync());
            var restaurantRole = (await read.Roles.SingleAsync(r => r.Name == "Restaurant")).Id;
            var courierRole = (await read.Roles.SingleAsync(r => r.Name == "Courier")).Id;
            Assert.False(await read.UserRoles.AnyAsync(r => r.RoleId == restaurantRole
                && read.UserRoles.Any(c => c.UserId == r.UserId && c.RoleId == courierRole)));
        }

        private static async Task<string[]> CaptureAsync(SqlTestDatabase database)
        {
            await using var db = database.Context();
            return await PreparatoryUpgradeTests.CaptureAsync(db, await PreparatoryUpgradeTests.ReadProjectionsAsync(db));
        }
    }
}
