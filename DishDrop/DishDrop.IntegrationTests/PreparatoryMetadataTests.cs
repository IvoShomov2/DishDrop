using DishDrop.Data;
using DishDrop.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace DishDrop.IntegrationTests
{
    [Trait("Category", "NoDatabase")]
    public class PreparatoryMetadataTests
    {
        [Theory]
        [InlineData("DeliveryAssignmentHistory", "AssignedByUserId", "nvarchar(450)", 450, null, null)]
        [InlineData("DeliveryAssignmentHistory", "ReleasedByUserId", "nvarchar(450)", 450, null, null)]
        [InlineData("ApplicationUser", "IsBlockPending", "bit", null, null, null)]
        [InlineData("CourierProfile", "IsActive", "bit", null, null, null)]
        [InlineData("CartItem", "DishId", "int", null, null, null)]
        [InlineData("OrderItem", "DishId", "int", null, null, null)]
        [InlineData("OrderItem", "UnitPrice", "decimal(18,2)", null, 18, 2)]
        [InlineData("Restaurant", "DeliveryAreaId", "int", null, null, null)]
        [InlineData("MenuCategory", "RestaurantId", "int", null, null, null)]
        [InlineData("Dish", "Price", "decimal(18,2)", null, 18, 2)]
        [InlineData("Dish", "PortionText", "nvarchar(50)", 50, null, null)]
        public void TargetColumns_HaveApprovedNullabilityTypesAndDefaults(string entityName, string propertyName,
            string sqlType, int? length, int? precision, int? scale)
        {
            using var context = CreateContext();
            var entity = context.GetService<IDesignTimeModel>().Model.FindEntityType(
                typeof(Restaurant).Assembly.GetType("DishDrop.Data.Entities." + entityName)!)!;
            var property = entity.FindProperty(propertyName)!;
            Assert.Equal(entityName == "DeliveryAssignmentHistory", property.IsNullable);
            Assert.Equal(sqlType, property.GetColumnType());
            Assert.Equal(length, property.GetMaxLength());
            Assert.Equal(precision, property.GetPrecision());
            Assert.Equal(scale, property.GetScale());
            if (entityName == "ApplicationUser" || entityName == "CourierProfile")
            {
                Assert.Equal(entityName == "CourierProfile", property.GetDefaultValue());
            }
            else
            {
                Assert.Null(property.FindAnnotation(RelationalAnnotationNames.DefaultValue));
            }
            Assert.Null(property.GetDefaultValueSql());
            Assert.Equal(entityName == "ApplicationUser" || entityName == "CourierProfile" ? ValueGenerated.OnAdd : ValueGenerated.Never, property.ValueGenerated);
        }

        [Theory]
        [InlineData("DeliveryAssignmentHistory", "AssignedByUserId", "ApplicationUser", "AssignedByUser", "DeliveryClaims", true)]
        [InlineData("DeliveryAssignmentHistory", "ReleasedByUserId", "ApplicationUser", "ReleasedByUser", "DeliveryReleases", true)]
        [InlineData("CartItem", "DishId", "Dish", "Dish", "CartItems", false)]
        [InlineData("OrderItem", "DishId", "Dish", "Dish", "OrderItems", false)]
        [InlineData("Restaurant", "DeliveryAreaId", "DeliveryArea", "DeliveryArea", "Restaurants", false)]
        [InlineData("MenuCategory", "RestaurantId", "Restaurant", "Restaurant", "Categories", false)]
        public void TargetForeignKeys_HaveExplicitNoActionInversesAndApprovedIndexes(string entityName,
            string propertyName, string principalName, string referenceName, string inverseName, bool nonclustered)
        {
            using var context = CreateContext();
            var entity = context.GetService<IDesignTimeModel>().Model.FindEntityType(
                typeof(Restaurant).Assembly.GetType("DishDrop.Data.Entities." + entityName)!)!;
            var property = entity.FindProperty(propertyName)!;
            var navigation = entity.FindNavigation(referenceName)!;
            var fk = navigation.ForeignKey;
            var index = entityName == "MenuCategory"
                ? entity.FindIndex(new[] { property, entity.FindProperty("NormalizedName")! })!
                : entity.FindIndex(new[] { property })!;
            Assert.Equal(entityName != "DeliveryAssignmentHistory", fk.IsRequired);
            Assert.False(fk.IsUnique);
            Assert.Equal(DeleteBehavior.NoAction, fk.DeleteBehavior);
            Assert.Same(property, Assert.Single(fk.Properties));
            var principalTable = principalName == "ApplicationUser" ? "AspNetUsers" : principalName;
            Assert.Equal($"FK_{entityName}_{principalTable}_{propertyName}", fk.GetConstraintName());
            Assert.Equal(principalName, fk.PrincipalEntityType.ClrType.Name);
            Assert.Equal(inverseName, fk.PrincipalToDependent!.Name);
            Assert.True(fk.PrincipalToDependent.IsCollection);
            Assert.Equal(entityName == "MenuCategory" ? "IX_MenuCategory_RestaurantId_NormalizedName" : $"IX_{entityName}_{propertyName}", index.GetDatabaseName());
            Assert.Equal(entityName == "MenuCategory", index.IsUnique);
            Assert.Null(index.GetFilter());
            if (nonclustered)
            {
                Assert.Equal(false, index.IsClustered());
            }
        }

        private static ApplicationDbContext CreateContext()
        {
            return new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer("Data Source=unused").Options);
        }
    }
}
