using DishDrop.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    [Trait("Category", "Database")]
    public class SimplificationMigrationTests
    {
        [Theory]
        [InlineData("20261114175432_AddInitialBusinessSchema")]
        [InlineData("20261205135240_ExpandAssignmentActors")]
        public async Task EmptyBusinessUpgrade_PreservesAllIdentityDataAndUnrelatedTooling(string baseline)
        {
            await using var database = await SqlTestDatabase.CreateAsync(false);
            await using var db = database.Context();
            await db.GetService<IMigrator>().MigrateAsync(baseline);
            await db.Database.ExecuteSqlRawAsync(IdentityFixture);
            var expanded = baseline == PreparatoryUpgradeTests.LastExpand;
            if (expanded)
            {
                await db.Database.ExecuteSqlRawAsync("""
                    UPDATE AspNetUsers SET IsBlockPending=CASE Id WHEN N'active-pending' THEN 1 WHEN N'inactive-known' THEN 0 END;
                    """);
            }
            var projections = await PreparatoryUpgradeTests.ReadProjectionsAsync(db);
            projections["AspNetUsers"] = projections["AspNetUsers"].Except(new[] { "IsBlockPending" }).ToArray();
            var before = await PreparatoryUpgradeTests.CaptureAsync(db, projections);
            await db.Database.MigrateAsync();
            // Removed business tables were empty; retain every Identity/tooling projection.
            var retained = new SortedDictionary<string, string[]>(projections.Where(p => p.Key.StartsWith("AspNet") || p.Key == "sysdiagrams")
                .ToDictionary(p => p.Key, p => p.Value), StringComparer.Ordinal);
            Assert.Equal(before.Where(r => r.StartsWith("AspNet") || r.StartsWith("sysdiagrams")),
                await PreparatoryUpgradeTests.CaptureAsync(db, retained));
            Assert.Equal(3, await db.Users.CountAsync());
            Assert.False((await db.Users.SingleAsync(u => u.Id == "unknown-pending")).IsBlockPending);
            Assert.Equal(expanded, (await db.Users.SingleAsync(u => u.Id == "active-pending")).IsBlockPending);
            Assert.False((await db.Users.SingleAsync(u => u.Id == "inactive-known")).IsActive);
            Assert.False((await db.Users.SingleAsync(u => u.Id == "inactive-known")).IsBlockPending);
            Assert.False(db.Database.HasPendingModelChanges());
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            var final = await PreparatoryUpgradeTests.ReadProjectionsAsync(db);
            var values = await PreparatoryUpgradeTests.CaptureAsync(db, final);
            var schema = await PreparatoryUpgradeTests.CaptureSchemaAsync(db);
            await db.Database.MigrateAsync();
            Assert.Equal(values, await PreparatoryUpgradeTests.CaptureAsync(db, final));
            Assert.Equal(schema.ToArray(), (await PreparatoryUpgradeTests.CaptureSchemaAsync(db)).ToArray());
            Assert.Equal(29, final.Count); // 28 application tables plus preserved sysdiagrams.
        }

        [Theory]
        [InlineData("20261114175432_AddInitialBusinessSchema")]
        [InlineData("20261205135240_ExpandAssignmentActors")]
        public async Task PopulatedLegacyData_StopsBeforeDestructionAndRollsBackWithoutPartialChanges(string baseline)
        {
            await using var database = await SqlTestDatabase.CreateAsync(false);
            await using var db = database.Context();
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync(baseline);
            await db.Database.ExecuteSqlRawAsync(PreparatoryUpgradeTests.LegacyFixture);
            await migrator.MigrateAsync(EnumMigration(db));
            var projections = await PreparatoryUpgradeTests.ReadProjectionsAsync(db);
            var before = await PreparatoryUpgradeTests.CaptureAsync(db, projections);
            var schema = await PreparatoryUpgradeTests.CaptureSchemaAsync(db);
            var history = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
            var error = await Assert.ThrowsAsync<SqlException>(() => db.Database.MigrateAsync());
            Assert.Equal(51020, error.Number);
            Assert.Contains("Allergen", error.Message); Assert.Contains("mapping/retention", error.Message);
            Assert.Equal(before, await PreparatoryUpgradeTests.CaptureAsync(db, projections));
            Assert.Equal(schema.ToArray(), (await PreparatoryUpgradeTests.CaptureSchemaAsync(db)).ToArray());
            Assert.Equal(history, await db.Database.GetAppliedMigrationsAsync());
        }

        [Fact]
        public async Task OverlengthIdentityNames_StopWithoutTruncationOrFlagInitialization()
        {
            await using var database = await SqlTestDatabase.CreateAsync(false);
            await using var db = database.Context();
            await db.GetService<IMigrator>().MigrateAsync(EnumMigration(db));
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO AspNetUsers (Id,FirstName,LastName,EmailConfirmed,PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount)
                VALUES (N'overlength',REPLICATE(N'x',51),N'Preserved',0,0,0,0,0);
                """);
            var columns = await PreparatoryUpgradeTests.ReadProjectionsAsync(db);
            var before = await PreparatoryUpgradeTests.CaptureAsync(db, columns);
            var error = await Assert.ThrowsAsync<SqlException>(() => db.Database.MigrateAsync());
            Assert.Equal(51022, error.Number); Assert.Contains("50-character", error.Message);
            Assert.Equal(before, await PreparatoryUpgradeTests.CaptureAsync(db, columns));
        }

        [Fact]
        public async Task ContractDown_RefusesUnsafeReversalWithoutChangingTargetDataOrSchema()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await DatabaseSchemaTests.SeedAsync(database);
            await using var db = database.Context();
            var columns = await PreparatoryUpgradeTests.ReadProjectionsAsync(db);
            var data = await PreparatoryUpgradeTests.CaptureAsync(db, columns);
            var schema = await PreparatoryUpgradeTests.CaptureSchemaAsync(db);
            var error = await Assert.ThrowsAsync<SqlException>(() => db.GetService<IMigrator>().MigrateAsync(PreparatoryUpgradeTests.LastExpand));
            Assert.Equal(51021, error.Number);
            Assert.Equal(data, await PreparatoryUpgradeTests.CaptureAsync(db, columns));
            Assert.Equal(schema.ToArray(), (await PreparatoryUpgradeTests.CaptureSchemaAsync(db)).ToArray());
            Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
        }

        [Fact]
        public async Task InDelivery_IsAppendOnlyAndDownRefusesRecordsWithoutReinterpretingLegacyStatuses()
        {
            Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 }, Enum.GetValues<Data.Enums.OrderStatus>().Select(v => (int)v));
            Assert.Equal(4, (int)Data.Enums.OrderStatus.Completed);
            Assert.Equal(7, (int)Data.Enums.OrderStatus.RequiresResolution);
            await using var database = await SqlTestDatabase.CreateAsync(false);
            await using var db = database.Context();
            await db.GetService<IMigrator>().MigrateAsync(EnumMigration(db));
            await db.Database.ExecuteSqlRawAsync(PreparatoryUpgradeTests.LegacyFixture);
            await db.Database.ExecuteSqlRawAsync("UPDATE [Order] SET [Status]=9; UPDATE OrderStatusHistory SET ToStatus=9;");
            var error = await Assert.ThrowsAsync<SqlException>(() => db.GetService<IMigrator>().MigrateAsync(PreparatoryUpgradeTests.LastExpand));
            Assert.Equal(51019, error.Number);
            Assert.Equal(9, await db.Database.SqlQueryRaw<int>("SELECT Status AS [Value] FROM [Order]").SingleAsync());
        }

        [Fact]
        public async Task FinalSqlCatalog_MatchesEveryMappedColumnTypeLengthNullabilityAndDefaultPresence()
        {
            await using var database = await SqlTestDatabase.CreateAsync();
            await using var db = database.Context();
            var model = db.GetService<IDesignTimeModel>().Model.GetRelationalModel();
            var expected = model.Tables.SelectMany(t => t.Columns.Select(c => (Key: t.Name + "." + c.Name, Column: c)))
                .ToDictionary(x => x.Key, x => x.Column, StringComparer.Ordinal);
            await db.Database.OpenConnectionAsync();
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = """
                SELECT t.name,c.name,TYPE_NAME(c.user_type_id),c.max_length,c.precision,c.scale,c.is_nullable,c.default_object_id
                FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id
                WHERE t.name <> '__EFMigrationsHistory' ORDER BY t.name,c.column_id
                """;
            await using var reader = await command.ExecuteReaderAsync();
            var count = 0;
            while (await reader.ReadAsync())
            {
                var key = reader.GetString(0) + "." + reader.GetString(1);
                Assert.True(expected.TryGetValue(key, out var column), key);
                var type = reader.GetString(2);
                if (type == "nvarchar" || type == "nchar")
                {
                    var length = reader.GetInt16(3); type += "(" + (length == -1 ? "max" : (length / 2).ToString()) + ")";
                }
                else if (type == "varchar" || type == "char" || type == "binary" || type == "varbinary")
                {
                    var length = reader.GetInt16(3); type += "(" + (length == -1 ? "max" : length.ToString()) + ")";
                }
                else if (type == "decimal" || type == "numeric")
                {
                    type += "(" + reader.GetByte(4) + "," + reader.GetByte(5) + ")";
                }
                else if (type == "timestamp")
                {
                    type = "rowversion";
                }
                Assert.Equal(column!.StoreType, type);
                Assert.Equal(column.IsNullable, reader.GetBoolean(6));
                var hasDefault = column.DefaultValueSql != null || column.PropertyMappings.Any(p =>
                    p.Property.FindAnnotation(RelationalAnnotationNames.DefaultValue) != null);
                Assert.Equal(hasDefault, reader.GetInt32(7) != 0);
                count++;
            }
            Assert.Equal(206, count); Assert.Equal(expected.Count, count);
        }

        private static string EnumMigration(ApplicationDbContext db)
        {
            return db.Database.GetMigrations().Single(m => m.EndsWith("_AppendInDeliveryStatus", StringComparison.Ordinal));
        }

        internal const string IdentityFixture = """
            INSERT INTO AspNetUsers (Id,FirstName,LastName,UserName,NormalizedUserName,Email,NormalizedEmail,
                PasswordHash,SecurityStamp,ConcurrencyStamp,PhoneNumber,EmailConfirmed,PhoneNumberConfirmed,
                TwoFactorEnabled,LockoutEnabled,AccessFailedCount,IsActive,CreatedAtUtc)
            VALUES (N'unknown-pending',N'',N'',N'synthetic-one',N'SYNTHETIC-ONE',N'one@example.invalid',N'ONE@EXAMPLE.INVALID',
                N'synthetic-hash',N'synthetic-security',N'synthetic-concurrency',N'000',0,0,0,0,0,1,'2026-01-01'),
                (N'active-pending',N'Synthetic',N'Active',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,1,0,0,0,0,1,'2026-01-02'),
                (N'inactive-known',N'Synthetic',N'Inactive',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,0,0,0,0,0,0,'2026-01-03');
            INSERT INTO AspNetRoles (Id,Name,NormalizedName,ConcurrencyStamp) VALUES (N'kept-role',N'Customer',N'CUSTOMER',N'synthetic-role-stamp');
            INSERT INTO AspNetUserRoles VALUES (N'unknown-pending',N'kept-role');
            INSERT INTO AspNetUserClaims (UserId,ClaimType,ClaimValue) VALUES (N'unknown-pending',N'synthetic-type',N'synthetic-claim');
            INSERT INTO AspNetRoleClaims (RoleId,ClaimType,ClaimValue) VALUES (N'kept-role',N'synthetic-role-type',N'synthetic-role-claim');
            INSERT INTO AspNetUserLogins (LoginProvider,ProviderKey,ProviderDisplayName,UserId)
            VALUES (N'synthetic-provider',N'synthetic-key',N'synthetic-display',N'unknown-pending');
            INSERT INTO AspNetUserTokens (UserId,LoginProvider,Name,Value)
            VALUES (N'unknown-pending',N'synthetic-provider',N'synthetic-token',N'synthetic-value');
            CREATE TABLE dbo.sysdiagrams (diagram_id int NOT NULL PRIMARY KEY, synthetic_payload nvarchar(50) NULL);
            INSERT INTO dbo.sysdiagrams VALUES (1,N'synthetic tooling payload');
            """;
    }
}
