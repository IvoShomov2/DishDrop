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
        internal const string LastExpand = "20261205135240_ExpandAssignmentActors";
        private const string Baseline = "20261114175432_AddInitialBusinessSchema";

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
            var originalSchema = await CaptureSchemaAsync(db);
            var allowedAdditions = new HashSet<string>(StringComparer.Ordinal);
            var additions = db.Database.GetMigrations().SkipWhile(m => m != Baseline).Skip(1).Take(8).ToArray();
            var expected = new[]
            {
                "ExpandRestaurantOwner", "ExpandRestaurantDeliveryFee", "ExpandCategoryRestaurant", "ExpandDishPriceAndPortion", "ExpandRestaurantPhysicalArea",
                "ExpandItemDishLinks", "ExpandAccountAndCourierState", "ExpandAssignmentActors"
            };
            Assert.Equal(expected.Length, additions.Length);
            for (var i = 0; i < additions.Length; i++)
            {
                Assert.EndsWith("_" + expected[i], additions[i], StringComparison.Ordinal);
                await migrator.MigrateAsync(additions[i]);
                Assert.Equal(before, await CaptureAsync(db, projections));
                await AssertAddedColumnsAsync(db, projections);
                foreach (var addition in Additions[i])
                {
                    Assert.True(allowedAdditions.Add(addition));
                }
                var schema = await CaptureSchemaAsync(db);
                foreach (var entry in originalSchema)
                {
                    Assert.Equal(entry.Value, schema[entry.Key]);
                }
                Assert.Equal(allowedAdditions.OrderBy(x => x, StringComparer.Ordinal),
                    schema.Keys.Except(originalSchema.Keys).OrderBy(x => x, StringComparer.Ordinal));
                Assert.Equal(i + 3, (await db.Database.GetAppliedMigrationsAsync()).Count());
            }
            var finalSchema = await CaptureSchemaAsync(db);
            var finalRows = await CaptureAsync(db, await ReadProjectionsAsync(db));
            var applied = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
            await migrator.MigrateAsync(LastExpand);
            Assert.Equal(applied, await db.Database.GetAppliedMigrationsAsync());
            Assert.Equal(finalRows, await CaptureAsync(db, await ReadProjectionsAsync(db)));
            Assert.Equal(finalSchema.ToArray(), (await CaptureSchemaAsync(db)).ToArray());
            Assert.False(db.Database.HasPendingModelChanges());
        }

        internal static async Task<SortedDictionary<string, string[]>> ReadProjectionsAsync(ApplicationDbContext db)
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

        internal static async Task<string[]> CaptureAsync(ApplicationDbContext db,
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

        // Exact additive object manifest, in migration order. Existing catalog values
        // must remain identical; any unlisted new object fails the rehearsal.
        private static readonly string[][] Additions =
        {
            new[] { "Column:Restaurant.OwnerId", "Index:IX_Restaurant_OwnerId", "FK:FK_Restaurant_AspNetUsers_OwnerId" },
            new[] { "Column:Restaurant.DeliveryFee", "Check:CK_Restaurant_DeliveryFee" },
            new[] { "Column:MenuCategory.RestaurantId", "Index:IX_MenuCategory_RestaurantId", "FK:FK_MenuCategory_Restaurant_RestaurantId" },
            new[] { "Column:Dish.Price", "Column:Dish.PortionText", "Check:CK_Dish_Price", "Check:CK_Dish_PortionText" },
            new[] { "Column:Restaurant.DeliveryAreaId", "Index:IX_Restaurant_DeliveryAreaId", "FK:FK_Restaurant_DeliveryArea_DeliveryAreaId" },
            new[] { "Column:CartItem.DishId", "Column:OrderItem.DishId", "Column:OrderItem.UnitPrice",
                "Index:IX_CartItem_DishId", "Index:IX_OrderItem_DishId", "FK:FK_CartItem_Dish_DishId",
                "FK:FK_OrderItem_Dish_DishId", "Check:CK_OrderItem_UnitPrice" },
            new[] { "Column:AspNetUsers.IsBlockPending", "Column:CourierProfile.IsActive" },
            new[] { "Column:DeliveryAssignmentHistory.AssignedByUserId", "Column:DeliveryAssignmentHistory.ReleasedByUserId",
                "Index:IX_DeliveryAssignmentHistory_AssignedByUserId", "Index:IX_DeliveryAssignmentHistory_ReleasedByUserId",
                "FK:FK_DeliveryAssignmentHistory_AspNetUsers_AssignedByUserId",
                "FK:FK_DeliveryAssignmentHistory_AspNetUsers_ReleasedByUserId", "Check:CK_DeliveryAssignmentHistory_ReleaseActor" }
        };

        internal static async Task<SortedDictionary<string, string>> CaptureSchemaAsync(ApplicationDbContext db)
        {
            await db.Database.OpenConnectionAsync();
            try
            {
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText = """
                    SELECT N'Column:' + t.name + N'.' + c.name AS [Key],
                        (SELECT TYPE_NAME(c.user_type_id) AS [Type], c.max_length, c.precision, c.scale,
                            c.is_nullable, c.is_identity, c.is_computed, c.collation_name,
                            dc.definition AS [Default], cc.definition AS Computed
                         FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER) AS [Value]
                    FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id
                    LEFT JOIN sys.default_constraints dc ON dc.object_id=c.default_object_id
                    LEFT JOIN sys.computed_columns cc ON cc.object_id=c.object_id AND cc.column_id=c.column_id
                    WHERE t.name <> N'__EFMigrationsHistory'
                    UNION ALL
                    SELECT N'Index:' + i.name,
                        (SELECT t.name AS [Table], i.type_desc, i.is_unique, i.is_primary_key,
                            i.is_unique_constraint, i.is_disabled, i.filter_definition,
                            (SELECT c.name, ic.key_ordinal, ic.is_descending_key, ic.is_included_column
                             FROM sys.index_columns ic JOIN sys.columns c
                               ON c.object_id=ic.object_id AND c.column_id=ic.column_id
                             WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id
                             ORDER BY ic.index_column_id FOR JSON PATH) AS [Columns]
                         FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER)
                    FROM sys.indexes i JOIN sys.tables t ON t.object_id=i.object_id
                    WHERE t.name <> N'__EFMigrationsHistory' AND i.index_id > 0
                    UNION ALL
                    SELECT N'FK:' + f.name,
                        (SELECT OBJECT_NAME(f.parent_object_id) AS [Table],
                            OBJECT_NAME(f.referenced_object_id) AS PrincipalTable,
                            f.delete_referential_action_desc, f.update_referential_action_desc,
                            f.is_disabled, f.is_not_trusted,
                            (SELECT COL_NAME(fc.parent_object_id,fc.parent_column_id) AS [Column],
                                COL_NAME(fc.referenced_object_id,fc.referenced_column_id) AS PrincipalColumn
                             FROM sys.foreign_key_columns fc WHERE fc.constraint_object_id=f.object_id
                             ORDER BY fc.constraint_column_id FOR JSON PATH) AS [Columns]
                         FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER)
                    FROM sys.foreign_keys f
                    UNION ALL
                    SELECT N'Check:' + c.name,
                        (SELECT OBJECT_NAME(c.parent_object_id) AS [Table], c.definition,
                            c.is_disabled, c.is_not_trusted
                         FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER)
                    FROM sys.check_constraints c
                    """;
                await using var reader = await command.ExecuteReaderAsync();
                var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
                while (await reader.ReadAsync())
                {
                    result.Add(reader.GetString(0), reader.GetString(1));
                }
                return result;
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

        internal const string LegacyFixture = """
            INSERT INTO AspNetUsers (Id, FirstName, LastName, IsActive, EmailConfirmed,
                PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES (N'customer', N'Existing', N'Customer', 1, 0, 0, 0, 0, 0),
                   (N'courier', N'Existing', N'Courier', 0, 1, 0, 0, 0, 0),
                   (N'owner', N'Existing', N'Owner', 1, 1, 0, 0, 0, 0),
                   (N'employee', N'Synthetic', N'Employee', 1, 0, 0, 0, 0, 0),
                   (N'admin', N'Synthetic', N'Admin', 1, 1, 0, 0, 0, 0);
            -- Synthetic active, unconfirmed, role-less account: no real account data is used.
            INSERT INTO AspNetUsers (Id, FirstName, LastName, UserName, NormalizedUserName,
                Email, NormalizedEmail, IsActive, EmailConfirmed, PhoneNumberConfirmed,
                TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES (N'synthetic-unconfirmed', N'Synthetic', N'Account', N'synthetic@example.invalid',
                N'SYNTHETIC@EXAMPLE.INVALID', N'synthetic@example.invalid', N'SYNTHETIC@EXAMPLE.INVALID',
                1, 0, 0, 0, 0, 0);
            INSERT INTO AspNetRoles (Id, Name, NormalizedName)
            VALUES (N'role-customer', N'Customer', N'CUSTOMER'), (N'role-restaurant', N'Restaurant', N'RESTAURANT'),
                (N'role-courier', N'Courier', N'COURIER'), (N'role-admin', N'Admin', N'ADMIN');
            INSERT INTO AspNetUserRoles (UserId, RoleId)
            VALUES (N'customer', N'role-customer'), (N'owner', N'role-customer'),
                (N'owner', N'role-restaurant'), (N'employee', N'role-restaurant'),
                (N'courier', N'role-customer'), (N'courier', N'role-courier'), (N'admin', N'role-admin');
            INSERT INTO City (Name, NormalizedName, IsActive) VALUES (N'Legacy city', N'LEGACY CITY', 1);
            DECLARE @city int = SCOPE_IDENTITY();
            INSERT INTO DeliveryArea (CityId, Name, NormalizedName, IsActive)
            VALUES (@city, N'First area', N'FIRST AREA', 1), (@city, N'Second area', N'SECOND AREA', 0);
            DECLARE @area int = SCOPE_IDENTITY();
            INSERT INTO Restaurant (CityId, Name, Slug, Description, Address, PhoneNumber,
                ApprovalStatus, IsActive, IsAcceptingOrders, MinimumOrderAmount,
                EstimatedPreparationMinutes, CreatedAtUtc)
            VALUES (@city, N'Legacy restaurant', N'legacy', N'Original description', N'Original address',
                N'000', 1, 1, 1, 8, 25, '2026-01-01');
            DECLARE @restaurant int = SCOPE_IDENTITY();
            INSERT INTO RestaurantStaff (RestaurantId, UserId, StaffRole, IsActive, CreatedAtUtc)
            VALUES (@restaurant, N'owner', 0, 1, '2026-01-01'),
                (@restaurant, N'employee', 1, 1, '2026-01-01');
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
            INSERT INTO CustomerAddress (UserId,DeliveryAreaId,Label,StreetAddress,Building,IsDefault)
            VALUES (N'customer',@area,N'Legacy label',N'Original street',N'Original building',1);
            INSERT INTO CuisineType (Name,NormalizedName,IsActive) VALUES (N'Legacy cuisine',N'LEGACY CUISINE',1);
            DECLARE @cuisine int=SCOPE_IDENTITY();
            INSERT INTO RestaurantCuisineType VALUES (@restaurant,@cuisine);
            INSERT INTO RestaurantScheduleException (RestaurantId,[Date],IsClosed) VALUES (@restaurant,'2026-01-03',0);
            DECLARE @exception int=SCOPE_IDENTITY();
            INSERT INTO RestaurantScheduleExceptionPeriod (RestaurantScheduleExceptionId,OpensAt,ClosesAt,ClosesNextDay)
            VALUES (@exception,'21:00','02:00',1);
            INSERT INTO Review (OrderId,RestaurantRating,DeliveryRating,Comment,ModerationStatus,CreatedAtUtc)
            VALUES (@order,5,4,N'Synthetic historical review',0,'2026-01-02');
            DECLARE @review int=SCOPE_IDENTITY();
            INSERT INTO ReviewReply (ReviewId,AuthorUserId,[Text],ModerationStatus,CreatedAtUtc)
            VALUES (@review,N'owner',N'Synthetic historical reply',0,'2026-01-02');
            INSERT INTO SupportTicket (CreatedByUserId,AssignedAdminId,OrderId,Subject,Category,Status,CreatedAtUtc,UpdatedAtUtc)
            VALUES (N'customer',N'admin',@order,N'Synthetic historical subject',0,0,'2026-01-02','2026-01-02');
            DECLARE @ticket int=SCOPE_IDENTITY();
            INSERT INTO SupportTicketMessage (SupportTicketId,AuthorUserId,[Text],CreatedAtUtc)
            VALUES (@ticket,N'customer',N'Synthetic historical message','2026-01-02');
            INSERT INTO Notification (RecipientUserId,Type,Title,Message,OrderId,SupportTicketId,CreatedAtUtc)
            VALUES (N'customer',0,N'Synthetic title',N'Synthetic message',@order,@ticket,'2026-01-02');
            INSERT INTO AuditLog (ActorUserId,[Action],EntityType,EntityId,Reason,CreatedAtUtc)
            VALUES (N'admin',N'LegacyAction',N'Order',N'legacy-order',N'Synthetic audit reason','2026-01-02');
            """;
    }
}
