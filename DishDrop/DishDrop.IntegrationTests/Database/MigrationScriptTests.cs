using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DishDrop.IntegrationTests.Database;

[Trait("Category", "Database")]
public class MigrationScriptTests
{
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
