using System.Security.Cryptography;
using System.Text;
using DishDrop.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class PreparatoryUpgradeTests
    {
        private const string Baseline = "20261205131444_ExpandRestaurantDeliveryFee";

        [Fact]
        public async Task EveryIntermediateMigration_PreservesAllOriginalRowsAndLeavesNewColumnsNull()
        {
            await using var database = await SqlTestDatabase.CreateAsync(migrate: false);
            await using var db = database.Context();
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync(Baseline);
            await db.Database.ExecuteSqlRawAsync(LegacyFixture);
            var projections = await ReadProjectionsAsync(db);
            Assert.Equal(49, projections.Count);
            var before = await CaptureAsync(db, projections);
            var additions = db.Database.GetMigrations().SkipWhile(m => m != Baseline).Skip(1).ToArray();
            var expected = new[]
            {
                "ExpandCategoryRestaurant", "ExpandDishPriceAndPortion", "ExpandRestaurantPhysicalArea",
                "ExpandItemDishLinks", "ExpandAccountAndCourierState", "ExpandAssignmentActors"
            };
            Assert.Equal(expected.Length, additions.Length);
            for (var i = 0; i < additions.Length; i++)
            {
                Assert.EndsWith("_" + expected[i], additions[i], StringComparison.Ordinal);
                await migrator.MigrateAsync(additions[i]);
                Assert.Equal(before, await CaptureAsync(db, projections));
                await AssertAddedColumnsAsync(db, projections);
                Assert.Equal(i + 5, (await db.Database.GetAppliedMigrationsAsync()).Count());
            }
            Assert.False(db.Database.HasPendingModelChanges());
        }

        private static async Task<SortedDictionary<string, string[]>> ReadProjectionsAsync(ApplicationDbContext db)
        {
            await db.Database.OpenConnectionAsync();
            try
            {
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText = """
                    SELECT t.name, c.name FROM sys.tables t
                    JOIN sys.columns c ON c.object_id = t.object_id
                    WHERE t.name <> N'__EFMigrationsHistory' ORDER BY t.name, c.column_id
                    """;
                await using var reader = await command.ExecuteReaderAsync();
                var columns = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
                while (await reader.ReadAsync())
                {
                    var table = reader.GetString(0);
                    if (!columns.TryGetValue(table, out var names))
                    {
                        names = new List<string>();
                        columns.Add(table, names);
                    }
                    names.Add(reader.GetString(1));
                }
                return new SortedDictionary<string, string[]>(
                    columns.ToDictionary(p => p.Key, p => p.Value.ToArray()), StringComparer.Ordinal);
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }

        private static async Task<string[]> CaptureAsync(ApplicationDbContext db,
            SortedDictionary<string, string[]> projections)
        {
            var results = new List<string>();
            await db.Database.OpenConnectionAsync();
            try
            {
                foreach (var (table, columns) in projections)
                {
                    // Identifiers come exclusively from this disposable database's
                    // baseline catalog. JSON includes every original column/rowversion.
                    var names = string.Join(",", columns.Select(Quote));
                    await using var command = db.Database.GetDbConnection().CreateCommand();
                    command.CommandText = $"SELECT (SELECT {names} FROM {Quote(table)} FOR JSON PATH, INCLUDE_NULL_VALUES)";
                    var result = await command.ExecuteScalarAsync();
                    var json = result as string;
                    if (json == null)
                    {
                        command.CommandText = $"SELECT COUNT(*) FROM {Quote(table)}";
                        Assert.Equal(0, Convert.ToInt32(await command.ExecuteScalarAsync()));
                        json = "[]";
                    }
                    // Sort serialized rows independently of heap/index scan order.
                    using var document = System.Text.Json.JsonDocument.Parse(json);
                    var rows = document.RootElement.EnumerateArray().Select(e => e.GetRawText())
                        .OrderBy(x => x, StringComparer.Ordinal);
                    results.Add(table + ":" + Convert.ToHexString(SHA256.HashData(
                        Encoding.UTF8.GetBytes(string.Join("\n", rows)))));
                }
                return results.ToArray();
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }

        private static async Task AssertAddedColumnsAsync(ApplicationDbContext db,
            SortedDictionary<string, string[]> baseline)
        {
            var current = await ReadProjectionsAsync(db);
            await db.Database.OpenConnectionAsync();
            try
            {
                foreach (var (table, columns) in current)
                {
                    foreach (var column in columns.Except(baseline[table]))
                    {
                        await using var command = db.Database.GetDbConnection().CreateCommand();
                        command.CommandText = $"SELECT COUNT(*) FROM {Quote(table)} WHERE {Quote(column)} IS NOT NULL";
                        Assert.Equal(0, Convert.ToInt32(await command.ExecuteScalarAsync()));
                        command.CommandText = """
                            SELECT is_nullable, default_object_id FROM sys.columns
                            WHERE object_id = OBJECT_ID(@table) AND name = @column
                            """;
                        var tableParameter = command.CreateParameter();
                        tableParameter.ParameterName = "@table";
                        tableParameter.Value = table;
                        command.Parameters.Add(tableParameter);
                        var columnParameter = command.CreateParameter();
                        columnParameter.ParameterName = "@column";
                        columnParameter.Value = column;
                        command.Parameters.Add(columnParameter);
                        await using var reader = await command.ExecuteReaderAsync();
                        Assert.True(await reader.ReadAsync());
                        Assert.True(reader.GetBoolean(0));
                        Assert.Equal(0, reader.GetInt32(1));
                    }
                }
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }

        private static string Quote(string identifier)
        {
            return "[" + identifier.Replace("]", "]]") + "]";
        }

        private const string LegacyFixture = """
            INSERT INTO AspNetUsers (Id, FirstName, LastName, IsActive, EmailConfirmed,
                PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES (N'customer', N'Existing', N'Customer', 1, 0, 0, 0, 0, 0),
                   (N'courier', N'Existing', N'Courier', 0, 1, 0, 0, 0, 0),
                   (N'owner', N'Existing', N'Owner', 1, 1, 0, 0, 0, 0);
            INSERT INTO City (Name, NormalizedName, IsActive) VALUES (N'Legacy city', N'LEGACY CITY', 1);
            DECLARE @city int = SCOPE_IDENTITY();
            INSERT INTO DeliveryArea (CityId, Name, NormalizedName, IsActive)
            VALUES (@city, N'First area', N'FIRST AREA', 1), (@city, N'Second area', N'SECOND AREA', 0);
            DECLARE @area int = SCOPE_IDENTITY();
            INSERT INTO Restaurant (CityId, OwnerId, Name, Slug, Description, Address, PhoneNumber,
                ApprovalStatus, IsActive, IsAcceptingOrders, DeliveryFee, MinimumOrderAmount,
                EstimatedPreparationMinutes, CreatedAtUtc)
            VALUES (@city, N'owner', N'Legacy restaurant', N'legacy', N'Original description', N'Original address',
                N'000', 1, 1, 1, 3.25, 8, 25, '2026-01-01');
            DECLARE @restaurant int = SCOPE_IDENTITY();
            INSERT INTO RestaurantStaff (RestaurantId, UserId, StaffRole, IsActive, CreatedAtUtc)
            VALUES (@restaurant, N'owner', 0, 1, '2026-01-01');
            INSERT INTO RestaurantDeliveryArea (RestaurantId, DeliveryAreaId, DeliveryFee, IsActive)
            SELECT @restaurant, Id, CASE WHEN IsActive = 1 THEN 2.50 ELSE 7.75 END, IsActive FROM DeliveryArea;
            INSERT INTO RestaurantWorkingPeriod (RestaurantId, DayOfWeek, OpensAt, ClosesAt, ClosesNextDay)
            VALUES (@restaurant, 1, '10:00', '22:00', 0);
            INSERT INTO Menu (RestaurantId, Name, Description, IsActive, DisplayOrder)
            VALUES (@restaurant, N'Legacy menu', N'Original menu text', 1, 0);
            DECLARE @menu int = SCOPE_IDENTITY();
            INSERT INTO MenuCategory (MenuId, Name, NormalizedName, IsActive, DisplayOrder)
            VALUES (@menu, N'Legacy category', N'LEGACY CATEGORY', 1, 0);
            DECLARE @category int = SCOPE_IDENTITY();
            INSERT INTO Dish (MenuCategoryId, Name, Description, ImagePath, IsActive, IsAvailable, DisplayOrder, CreatedAtUtc)
            VALUES (@category, N'Legacy dish', N'Original allergen description', N'legacy-image', 1, 0, 0, '2026-01-01');
            DECLARE @dish int = SCOPE_IDENTITY();
            INSERT INTO DishVariant (DishId, Name, NormalizedName, Price, PortionQuantity, PortionUnit, IsActive, IsAvailable, DisplayOrder)
            VALUES (@dish, N'Original variant', N'ORIGINAL VARIANT', 9, 350, 0, 1, 1, 0),
                   (@dish, N'Other variant', N'OTHER VARIANT', 12, 500, 0, 1, 0, 1);
            DECLARE @variant int = SCOPE_IDENTITY();
            INSERT INTO DishOptionGroup (DishId, Name, MinSelections, MaxSelections, IsActive, DisplayOrder)
            VALUES (@dish, N'Options', 0, 2, 1, 0);
            DECLARE @group int = SCOPE_IDENTITY();
            INSERT INTO DishOption (DishOptionGroupId, Name, AdditionalPrice, IsActive, IsAvailable, DisplayOrder)
            VALUES (@group, N'Original option', 1.50, 1, 1, 0);
            DECLARE @option int = SCOPE_IDENTITY();
            INSERT INTO Allergen (Code, Name) VALUES (N'LEGACY', N'Original allergen');
            DECLARE @allergen int = SCOPE_IDENTITY();
            INSERT INTO DishAllergen VALUES (@dish, @allergen);
            INSERT INTO DishOptionAllergen VALUES (@option, @allergen);
            INSERT INTO Cart (UserId, RestaurantId, UpdatedAtUtc) VALUES (N'customer', @restaurant, '2026-01-01');
            DECLARE @cart int = SCOPE_IDENTITY();
            INSERT INTO CartItem (CartId, DishVariantId, Quantity, SpecialInstructions)
            VALUES (@cart, @variant, 2, N'Original cart note');
            DECLARE @cartItem int = SCOPE_IDENTITY();
            INSERT INTO CartItemOption VALUES (@cartItem, @option);
            INSERT INTO [Order] (OrderNumber, CustomerId, RestaurantId, Status, Subtotal, DeliveryFee, TotalAmount,
                CurrencyCode, CustomerNote, CreatedAtUtc, EstimatedReadyAtUtc, CheckoutToken, CheckoutRequestHash,
                RestaurantNameSnapshot, PickupCitySnapshot, PickupAddressSnapshot, PickupPhoneSnapshot)
            VALUES (N'legacy-order', N'customer', @restaurant, 4, 27, 2.5, 29.5, N'EUR', N'Original order note',
                '2026-01-01', '2026-01-01T10:00:00', NEWID(), REPLICATE(N'a',64),
                N'Historical name', N'Historical city', N'Historical address', N'111');
            DECLARE @order int = SCOPE_IDENTITY();
            INSERT INTO OrderDeliveryAddress (OrderId, DeliveryAreaId, RecipientName, PhoneNumber, CityName,
                AreaName, StreetAddress, Building, Entrance, Floor, Apartment, DeliveryInstructions)
            VALUES (@order, @area, N'Original recipient', N'222', N'Historical city', N'Historical area',
                N'Historical street', N'B', N'E', N'F', N'A', N'Original instructions');
            INSERT INTO OrderItem (OrderId, DishVariantId, DishName, VariantName, BaseUnitPrice, OptionsUnitPrice,
                Quantity, LineTotal, SpecialInstructions)
            VALUES (@order, @variant, N'Historical dish', N'Historical variant', 12, 1.5, 2, 27, N'Original item note');
            DECLARE @item int = SCOPE_IDENTITY();
            INSERT INTO OrderItemOption (OrderItemId, DishOptionId, NameSnapshot, AdditionalPrice)
            VALUES (@item, @option, N'Historical option', 1.5);
            INSERT INTO CourierProfile (UserId, ApprovalStatus, VehicleType, IsAvailable, CreatedAtUtc, ApprovedAtUtc)
            VALUES (N'courier', 1, 0, 0, '2026-01-01', '2026-01-01');
            INSERT INTO CourierDeliveryArea VALUES (N'courier', @area);
            INSERT INTO Payment (OrderId, Method, Status, Amount, CurrencyCode, CollectedAtUtc, CollectedByUserId)
            VALUES (@order, 0, 1, 29.5, N'EUR', '2026-01-02', N'courier');
            INSERT INTO Delivery (OrderId, CourierId, DeliveryAreaId, Status, CreatedAtUtc, AssignedAtUtc, PickedUpAtUtc, DeliveredAtUtc)
            VALUES (@order, N'courier', @area, 3, '2026-01-01', '2026-01-01', '2026-01-01T10:00:00', '2026-01-02');
            DECLARE @delivery int = SCOPE_IDENTITY();
            INSERT INTO DeliveryAssignmentHistory (DeliveryId, CourierId, AssignedAtUtc, ReleasedAtUtc, ReleaseReason)
            VALUES (@delivery, N'courier', '2026-01-01', '2026-01-02', N'Historical release');
            INSERT INTO OrderStatusHistory (OrderId, FromStatus, ToStatus, ChangedByUserId, ChangedAtUtc, Reason)
            VALUES (@order, 3, 4, N'courier', '2026-01-02', N'Historical completion');
            INSERT INTO DeliveryStatusHistory (DeliveryId, FromStatus, ToStatus, ChangedByUserId, ChangedAtUtc, Reason)
            VALUES (@delivery, 2, 3, N'courier', '2026-01-02', N'Historical completion');
            INSERT INTO RestaurantApprovalHistory (RestaurantId, FromStatus, ToStatus, ChangedByUserId, ChangedAtUtc, Reason)
            VALUES (@restaurant, NULL, 1, N'owner', '2026-01-01', N'Historical approval');
            INSERT INTO CourierApprovalHistory (CourierId, FromStatus, ToStatus, ChangedByUserId, ChangedAtUtc, Reason)
            VALUES (N'courier', NULL, 1, N'owner', '2026-01-01', N'Historical approval');
            """;
    }
}
