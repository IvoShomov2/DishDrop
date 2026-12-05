using System.Collections;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using DishDrop.Data;
using DishDrop.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace DishDrop.IntegrationTests
{
    [Trait("Category", "NoDatabase")]
    public class NavigationMappingTests
    {
        [Fact]
        public void RestaurantDeliveryFee_IsRequiredDecimalWithoutDefaultsAndHasNamedCheck()
        {
            using var context = CreateContext();
            var restaurant = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Restaurant))!;
            var fee = restaurant.FindProperty(nameof(Restaurant.DeliveryFee))!;
            var constraint = Assert.Single(restaurant.GetCheckConstraints(), c => c.Name == "CK_Restaurant_DeliveryFee");

            Assert.Equal(typeof(decimal), fee.ClrType);
            Assert.False(fee.IsNullable);
            Assert.Equal("decimal(18,2)", fee.GetColumnType());
            Assert.Equal(18, fee.GetPrecision());
            Assert.Equal(2, fee.GetScale());
            Assert.Null(fee.FindAnnotation(RelationalAnnotationNames.DefaultValue));
            Assert.Null(fee.GetDefaultValueSql());
            Assert.Equal(ValueGenerated.Never, fee.ValueGenerated);
            Assert.Equal("[DeliveryFee] BETWEEN 0 AND 99.99", constraint.Sql);
            Assert.Equal(0m, new Restaurant().DeliveryFee);
        }

        [Fact]
        public void RestaurantOwner_IsRequiredOneToOneWithUniqueNonclusteredIndex()
        {
            using var context = CreateContext();
            var model = context.GetService<IDesignTimeModel>().Model;
            var restaurant = model.FindEntityType(typeof(Restaurant))!;
            var user = model.FindEntityType(typeof(ApplicationUser))!;
            var ownerId = restaurant.FindProperty(nameof(Restaurant.OwnerId))!;
            var owner = restaurant.FindNavigation(nameof(Restaurant.Owner))!;
            var ownedRestaurants = user.FindNavigation(nameof(ApplicationUser.OwnedRestaurant))!;
            var index = restaurant.FindIndex(new[] { ownerId })!;

            Assert.False(ownerId.IsNullable);
            Assert.Equal(450, ownerId.GetMaxLength());
            Assert.Equal("nvarchar(450)", ownerId.GetColumnType());
            Assert.Null(ownerId.GetDefaultValue());
            Assert.Null(ownerId.GetDefaultValueSql());
            Assert.Equal(ValueGenerated.Never, ownerId.ValueGenerated);
            Assert.Equal("FK_Restaurant_AspNetUsers_OwnerId", owner.ForeignKey.GetConstraintName());
            Assert.Equal(DeleteBehavior.NoAction, owner.ForeignKey.DeleteBehavior);
            Assert.True(owner.ForeignKey.IsRequired);
            Assert.True(owner.ForeignKey.IsUnique);
            Assert.Same(user, owner.ForeignKey.PrincipalEntityType);
            Assert.Equal(nameof(ApplicationUser.Id), Assert.Single(owner.ForeignKey.PrincipalKey.Properties).Name);
            Assert.Same(owner.ForeignKey, ownedRestaurants.ForeignKey);
            Assert.False(ownedRestaurants.IsCollection);
            Assert.Equal("IX_Restaurant_OwnerId", index.GetDatabaseName());
            Assert.True(index.IsUnique);
            Assert.Equal(false, index.IsClustered());
            Assert.Null(index.GetFilter());
        }

        private static ApplicationDbContext CreateContext()
        {
            // Metadata only: no database connection is opened by these tests.
            return new ApplicationDbContext(
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseSqlServer("Server=unused;Database=NavigationMetadata;Integrated Security=true")
                    .Options);
        }

        [Fact]
        public void DomainRelationships_HaveInversesForTheSameExplicitForeignKeys()
        {
            using var context = CreateContext();
            var relationships = context.Model.GetEntityTypes()
                .Where(e => e.ClrType.Namespace == typeof(Restaurant).Namespace)
                .SelectMany(e => e.GetForeignKeys())
                .ToList();

            Assert.NotEmpty(relationships);
            foreach (var relationship in relationships)
            {
                var dependentNavigation = relationship.DependentToPrincipal;
                var principalNavigation = relationship.PrincipalToDependent;
                Assert.NotNull(dependentNavigation);
                Assert.NotNull(principalNavigation);
                Assert.Same(relationship, principalNavigation.ForeignKey);
                Assert.Equal(relationship.DeclaringEntityType, principalNavigation.TargetEntityType);
                Assert.Equal(!relationship.IsUnique, principalNavigation.IsCollection);
                Assert.DoesNotContain(relationship.Properties, p => p.IsShadowProperty());

                var attribute = dependentNavigation.PropertyInfo!.GetCustomAttribute<ForeignKeyAttribute>();
                Assert.NotNull(attribute);
                Assert.Equal(Assert.Single(relationship.Properties).Name, attribute.Name);
            }
        }

        [Fact]
        public void Collections_AreInitializedAndUserRelationshipsRemainDistinct()
        {
            using var context = CreateContext();
            var entities = context.Model.GetEntityTypes()
                .Where(e => e.ClrType.Namespace == typeof(Restaurant).Namespace);

            foreach (var entity in entities)
            {
                var instance = Activator.CreateInstance(entity.ClrType)!;
                foreach (var navigation in entity.GetNavigations().Where(n => n.IsCollection))
                {
                    var property = navigation.PropertyInfo!;
                    Assert.Equal(typeof(ICollection<>), property.PropertyType.GetGenericTypeDefinition());
                    var collection = property.GetValue(instance);
                    Assert.NotNull(collection);
                    Assert.Equal(typeof(List<>), collection.GetType().GetGenericTypeDefinition());
                    Assert.Empty(((IEnumerable)collection).Cast<object>());
                    Assert.True(property.CanWrite);
                }
            }

            var user = context.Model.FindEntityType(typeof(ApplicationUser))!;
            var assigned = user.FindNavigation(nameof(ApplicationUser.DeliveryClaims))!.ForeignKey;
            var released = user.FindNavigation(nameof(ApplicationUser.DeliveryReleases))!.ForeignKey;
            Assert.NotSame(assigned, released);

            foreach (var name in new[]
            {
                nameof(ApplicationUser.UserClaims), nameof(ApplicationUser.UserLogins),
                nameof(ApplicationUser.UserTokens), nameof(ApplicationUser.UserRoles)
            })
            {
                Assert.Equal(DeleteBehavior.Cascade, user.FindNavigation(name)!.ForeignKey.DeleteBehavior);
            }

            // These existing one-to-one links permit a principal without its dependent.
            Assert.False(user.FindNavigation(nameof(ApplicationUser.CourierProfile))!.ForeignKey.IsRequiredDependent);
            Assert.False(context.Model.FindEntityType(typeof(Order))!
                .FindNavigation(nameof(Order.DeliveryAddress))!.ForeignKey.IsRequiredDependent);
        }
    }
}
