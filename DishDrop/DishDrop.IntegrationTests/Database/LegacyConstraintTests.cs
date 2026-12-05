using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace DishDrop.IntegrationTests.Database
{
    // Retired feature constraints remain verified on their historical schema;
    // their populated data must subsequently be refused by the contract gate.
    [Trait("Category", "Database")]
    public class LegacyConstraintTests
    {
        [Theory]
        [InlineData("DefaultAddress", 2601, "IX_CustomerAddress_UserId", "INSERT INTO CustomerAddress (UserId,DeliveryAreaId,Label,StreetAddress,IsDefault) SELECT UserId,DeliveryAreaId,N'Other',N'Synthetic',1 FROM CustomerAddress")]
        [InlineData("CompositePrimaryKey", 2627, "PK_RestaurantStaff", "INSERT INTO RestaurantStaff (RestaurantId,UserId,StaffRole,IsActive,CreatedAtUtc) SELECT TOP(1) RestaurantId,UserId,StaffRole,IsActive,CreatedAtUtc FROM RestaurantStaff")]
        [InlineData("VariantPrice", 547, "CK_DishVariant_Price", "UPDATE DishVariant SET Price=0")]
        [InlineData("VariantPortion", 547, "CK_DishVariant_Portion", "UPDATE DishVariant SET PortionQuantity=-1")]
        [InlineData("OptionPrice", 547, "CK_DishOption_Price", "UPDATE DishOption SET AdditionalPrice=-1")]
        [InlineData("Rating", 547, "CK_Review_Ratings", "UPDATE Review SET RestaurantRating=0")]
        [InlineData("ReviewUnique", 2601, "IX_Review_OrderId", "INSERT INTO Review (OrderId,RestaurantRating,ModerationStatus,CreatedAtUtc) SELECT OrderId,5,0,CreatedAtUtc FROM Review")]
        [InlineData("OptionSelectionLimits", 547, "CK_DishOptionGroup_Selections", "UPDATE DishOptionGroup SET MinSelections=3,MaxSelections=2")]
        [InlineData("ScheduleExceptionUnique", 2601, "IX_RestaurantScheduleException_RestaurantId_Date", "INSERT INTO RestaurantScheduleException (RestaurantId,[Date],IsClosed) SELECT RestaurantId,[Date],IsClosed FROM RestaurantScheduleException")]
        public async Task OriginalProtectionsRemainEnforcedBeforeApprovedContract(string scenario, int number, string constraint, string sql)
        {
            Assert.NotEmpty(scenario);
            await using var database = await SqlTestDatabase.CreateAsync(false);
            await using var db = database.Context();
            await db.GetService<IMigrator>().MigrateAsync(PreparatoryUpgradeTests.LastExpand);
            await db.Database.ExecuteSqlRawAsync(PreparatoryUpgradeTests.LegacyFixture);
            var columns = await PreparatoryUpgradeTests.ReadProjectionsAsync(db);
            var before = await PreparatoryUpgradeTests.CaptureAsync(db, columns);
            var error = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(sql));
            Assert.Equal(number, error.Number); Assert.Contains(constraint, error.Message);
            Assert.Equal(before, await PreparatoryUpgradeTests.CaptureAsync(db, columns));
        }
    }
}
