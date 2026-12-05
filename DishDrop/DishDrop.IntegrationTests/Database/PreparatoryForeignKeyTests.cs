using System.Collections;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Seeding;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class PreparatoryForeignKeyTests
    {
        [Theory]
        [InlineData("assigned", "valid")]
        [InlineData("assigned", "missing")]
        [InlineData("assigned", "delete")]
        [InlineData("released", "valid")]
        [InlineData("released", "missing")]
        [InlineData("released", "delete")]
        [InlineData("cart", "valid")]
        [InlineData("cart", "missing")]
        [InlineData("cart", "delete")]
        [InlineData("order", "valid")]
        [InlineData("order", "missing")]
        [InlineData("order", "delete")]
        [InlineData("area", "valid")]
        [InlineData("area", "missing")]
        [InlineData("area", "delete")]
        [InlineData("category", "valid")]
        [InlineData("category", "missing")]
        [InlineData("category", "delete")]
        public async Task NewForeignKey_RoundTripsOrRejectsOnlyTheIntendedConstraint(string group, string operation)
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await SeedAsync(database);
            await using var db = database.Context();
            var (parent, dependents, propertyName) = await CreateLinksAsync(db, group);
            db.Add(parent);
            db.AddRange(dependents);
            await db.SaveChangesAsync();

            var dependentType = db.Entry(dependents[0]).Metadata;
            var property = dependentType.FindProperty(propertyName)!;
            var fk = Assert.Single(dependentType.GetForeignKeys(), f => f.Properties.Contains(property));
            var parentKey = db.Entry(parent).Property(Assert.Single(fk.PrincipalKey.Properties).Name).CurrentValue!;
            var keys = dependents.Select(d => db.Entry(d).Property("Id").CurrentValue!).ToArray();
            Assert.All(dependents, d => Assert.Null(db.Entry(d).Property(propertyName).CurrentValue));

            if (operation == "missing")
            {
                db.Entry(dependents[0]).Property(propertyName).CurrentValue =
                    property.ClrType == typeof(int?) ? int.MaxValue : "nonexistent-actor";
                var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                AssertForeignKey(exception, fk.GetConstraintName()!);
                return;
            }

            foreach (var dependent in dependents)
            {
                db.Entry(dependent).Property(propertyName).CurrentValue = parentKey;
            }
            await db.SaveChangesAsync();

            if (operation == "delete")
            {
                // Dependents remain untracked in this separate context. The new
                // parent has no incoming legacy links or other actor references.
                await using var deletion = database.Context();
                var referenced = await deletion.FindAsync(parent.GetType(), parentKey);
                deletion.Remove(referenced!);
                var exception = await Assert.ThrowsAsync<DbUpdateException>(() => deletion.SaveChangesAsync());
                AssertForeignKey(exception, fk.GetConstraintName()!);
                await using var read = database.Context();
                Assert.NotNull(await read.FindAsync(parent.GetType(), parentKey));
                return;
            }

            await using var roundTrip = database.Context();
            var actualParent = await roundTrip.FindAsync(parent.GetType(), parentKey);
            var inverse = roundTrip.Entry(actualParent!).Collection(fk.PrincipalToDependent!.Name);
            await inverse.LoadAsync();
            Assert.Equal(2, ((IEnumerable)inverse.CurrentValue!).Cast<object>().Count());
            foreach (var key in keys)
            {
                var dependent = await roundTrip.FindAsync(dependentType.ClrType, key);
                Assert.Equal(parentKey, roundTrip.Entry(dependent!).Property(propertyName).CurrentValue);
                var reference = roundTrip.Entry(dependent!).Reference(fk.DependentToPrincipal!.Name);
                await reference.LoadAsync();
                Assert.Same(actualParent, reference.CurrentValue);
            }
            if (parentKey is string actorId)
            {
                Assert.Equal(450, actorId.Length);
            }
        }

        internal static async Task SeedAsync(SqlTestDatabase database)
        {
            await using var services = database.Services();
            await using var scope = services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>()
                .SeedAsync(true, Guid.NewGuid().ToString("N") + "aA1!");
        }

        private static async Task<(object Parent, object[] Dependents, string Property)> CreateLinksAsync(
            ApplicationDbContext db, string group)
        {
            switch (group)
            {
                case "assigned":
                case "released":
                    var actor = new ApplicationUser { Id = new string('a', 450), FirstName = "Actor", LastName = "Test" };
                    var deliveryOrder = await DatabaseSchemaTests.AddOrderAsync(db);
                    var delivery = new Delivery { OrderId = deliveryOrder.Id,
                        DeliveryAreaId = (await db.DeliveryAreas.FirstAsync()).Id };
                    db.Add(delivery);
                    await db.SaveChangesAsync();
                    var courierId = (await db.CourierProfiles.FirstAsync()).UserId;
                    var assignedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                    return (actor, new object[]
                    {
                        new DeliveryAssignmentHistory { DeliveryId = delivery.Id, CourierId = courierId,
                            AssignedAtUtc = assignedAt, ReleasedAtUtc = assignedAt.AddMinutes(1) },
                        new DeliveryAssignmentHistory { DeliveryId = delivery.Id, CourierId = courierId,
                            AssignedAtUtc = assignedAt.AddMinutes(2), ReleasedAtUtc = assignedAt.AddMinutes(3) }
                    }, group == "assigned" ? "AssignedByUserId" : "ReleasedByUserId");
                case "cart":
                case "order":
                    var dish = new Dish { MenuCategoryId = (await db.MenuCategories.FirstAsync()).Id,
                        Name = "Isolated", Description = "Test" };
                    var variantId = (await db.DishVariants.FirstAsync()).Id;
                    if (group == "cart")
                    {
                        var cartId = (await db.Carts.FirstAsync()).Id;
                        return (dish, new object[]
                        {
                            new CartItem { CartId = cartId, DishVariantId = variantId, Quantity = 1 },
                            new CartItem { CartId = cartId, DishVariantId = variantId, Quantity = 1 }
                        }, "DishId");
                    }
                    var order = await DatabaseSchemaTests.AddOrderAsync(db);
                    return (dish, new object[]
                    {
                        new OrderItem { OrderId = order.Id, DishVariantId = variantId, DishName = "Old",
                            VariantName = "Old", Quantity = 1, BaseUnitPrice = 1m, LineTotal = 1m },
                        new OrderItem { OrderId = order.Id, DishVariantId = variantId, DishName = "Old",
                            VariantName = "Old", Quantity = 1, BaseUnitPrice = 1m, LineTotal = 1m }
                    }, "DishId");
                case "area":
                    var cityId = (await db.Cities.SingleAsync()).Id;
                    var area = new DeliveryArea { CityId = cityId, Name = "Isolated", NormalizedName = "ISOLATED" };
                    return (area, new object[]
                    {
                        new Restaurant { CityId = cityId, Name = "First", Slug = "first", Description = "Test",
                            Address = "Test", PhoneNumber = "000", EstimatedPreparationMinutes = 1 },
                        new Restaurant { CityId = cityId, Name = "Second", Slug = "second", Description = "Test",
                            Address = "Test", PhoneNumber = "000", EstimatedPreparationMinutes = 1 }
                    }, "DeliveryAreaId");
                case "category":
                    var restaurant = new Restaurant
                    {
                        CityId = (await db.Cities.SingleAsync()).Id,
                        Name = "Isolated parent", Slug = "isolated-parent", Description = "Test",
                        Address = "Test", PhoneNumber = "000", EstimatedPreparationMinutes = 1
                    };
                    var menu = await db.Menus.FirstAsync();
                    return (restaurant, new object[]
                    {
                        new MenuCategory { MenuId = menu.Id, Name = "First", NormalizedName = "FIRST" },
                        new MenuCategory { MenuId = menu.Id, Name = "Second", NormalizedName = "SECOND" }
                    }, "RestaurantId");
                default:
                    throw new ArgumentOutOfRangeException(nameof(group));
            }
        }

        private static void AssertForeignKey(DbUpdateException exception, string expected)
        {
            var sql = Assert.IsType<SqlException>(exception.InnerException);
            Assert.Equal(547, sql.Number);
            Assert.Contains(expected, sql.Message, StringComparison.Ordinal);
        }
    }
}
