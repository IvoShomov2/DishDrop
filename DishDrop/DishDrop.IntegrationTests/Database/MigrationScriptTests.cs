using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace DishDrop.IntegrationTests.Database;

[Trait("Category", "Database")]
public class MigrationScriptTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("20261114175432_AddInitialBusinessSchema")]
    [InlineData("20261205135240_ExpandAssignmentActors")]
    public async Task VersionedIdempotentScript_UpgradesAndRepeatsWithIdentityAndTargetBusinessData(string baseline)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "docs/sql/20261205-database-simplification.sql")))
        {
            directory = directory.Parent;
        }
        Assert.NotNull(directory);
        var script = await File.ReadAllTextAsync(Path.Combine(directory.FullName, "docs/sql/20261205-database-simplification.sql"));
        await using var database = await SqlTestDatabase.CreateAsync(false);
        await using var db = database.Context();
        if (baseline != "0")
        {
            await db.GetService<IMigrator>().MigrateAsync(baseline);
            await db.Database.ExecuteSqlRawAsync(SimplificationMigrationTests.IdentityFixture);
        }
        await RunScriptAsync(db, script);
        if (baseline == "0")
        {
            await db.Database.ExecuteSqlRawAsync(SimplificationMigrationTests.IdentityFixture);
        }
        Assert.Equal(3, await db.Users.CountAsync());
        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
        await DatabaseSchemaTests.SeedAsync(database);
        var columns = await PreparatoryUpgradeTests.ReadProjectionsAsync(db);
        var rows = await PreparatoryUpgradeTests.CaptureAsync(db, columns);
        var schema = await PreparatoryUpgradeTests.CaptureSchemaAsync(db);
        await RunScriptAsync(db, script);
        Assert.Equal(rows, await PreparatoryUpgradeTests.CaptureAsync(db, columns));
        Assert.Equal(schema.ToArray(), (await PreparatoryUpgradeTests.CaptureSchemaAsync(db)).ToArray());
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task VersionedScript_RefusesPopulatedLegacyDataWithoutRemovingObjectsOrRows()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName,"docs/sql/20261205-database-simplification.sql")))
        {
            directory = directory.Parent;
        }
        Assert.NotNull(directory);
        var script = await File.ReadAllTextAsync(Path.Combine(directory.FullName,"docs/sql/20261205-database-simplification.sql"));
        await using var database = await SqlTestDatabase.CreateAsync(false);
        await using var db = database.Context();
        await db.GetService<IMigrator>().MigrateAsync(PreparatoryUpgradeTests.LastExpand);
        await db.Database.ExecuteSqlRawAsync(PreparatoryUpgradeTests.LegacyFixture);
        var columns = await PreparatoryUpgradeTests.ReadProjectionsAsync(db);
        var rows = await PreparatoryUpgradeTests.CaptureAsync(db,columns);
        var error = await Assert.ThrowsAsync<SqlException>(() => RunScriptAsync(db,script));
        Assert.Equal(51020,error.Number); Assert.Contains("mapping/retention",error.Message);
        Assert.Equal(rows,await PreparatoryUpgradeTests.CaptureAsync(db,columns));
        Assert.Equal(columns.Keys,(await PreparatoryUpgradeTests.ReadProjectionsAsync(db)).Keys);
        Assert.DoesNotContain(await db.Database.GetAppliedMigrationsAsync(),m => m.EndsWith("_SimplifyDatabaseContract"));
    }

    private static async Task RunScriptAsync(DishDrop.Data.ApplicationDbContext db, string script)
    {
        await db.Database.OpenConnectionAsync();
        try
        {
            foreach (var batch in Regex.Split(script, @"^GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            {
                if (!string.IsNullOrWhiteSpace(batch))
                {
                    await db.Database.ExecuteSqlRawAsync(batch);
                }
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    [Fact]
    public async Task DeliveredIdempotentScript_RunsTwiceWithoutSchemaOrDataLoss()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "docs/sql/initial-business-schema.sql")))
            directory = directory.Parent;
        Assert.NotNull(directory);
        var script = await File.ReadAllTextAsync(Path.Combine(directory.FullName, "docs/sql/initial-business-schema.sql"));
        await using var database = await SqlTestDatabase.CreateAsync(false);
        await using var db = database.Context();
        await db.Database.OpenConnectionAsync();
        for (var run = 0; run < 2; run++)
        {
            foreach (var batch in Regex.Split(script, @"^GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                if (!string.IsNullOrWhiteSpace(batch)) await db.Database.ExecuteSqlRawAsync(batch);
            Assert.Equal(2, (await db.Database.GetAppliedMigrationsAsync()).Count());
            if (run == 0)
            {
                // The current EF entity includes columns absent from this historical schema.
                await db.Database.ExecuteSqlRawAsync("""
                    INSERT INTO AspNetUsers (Id, FirstName, EmailConfirmed, PhoneNumberConfirmed,
                        TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
                    VALUES (N'script-preserved-user', N'Test', 0, 0, 0, 0, 0)
                    """);
            }
            Assert.Equal("Test", await db.Database.SqlQueryRaw<string>(
                "SELECT FirstName AS [Value] FROM AspNetUsers").SingleAsync());
        }
        // The delivered script intentionally remains the original two-migration baseline.
        // Verify that its database upgrades to the current model without losing its user.
        await db.Database.CloseConnectionAsync();
        await db.Database.MigrateAsync();
        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
        Assert.Equal("Test", (await db.Users.SingleAsync()).FirstName);
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
