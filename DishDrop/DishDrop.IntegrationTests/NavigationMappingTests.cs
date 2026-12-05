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
        public void RestaurantDeliveryFee_IsNullableDecimalWithoutDefaultsAndHasNamedCheck()
        {
            using var context = CreateContext();
            var restaurant = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Restaurant))!;
            var fee = restaurant.FindProperty(nameof(Restaurant.DeliveryFee))!;
            var constraint = Assert.Single(restaurant.GetCheckConstraints(), c => c.Name == "CK_Restaurant_DeliveryFee");

            Assert.Equal(typeof(decimal?), fee.ClrType);
            Assert.True(fee.IsNullable);
            Assert.Equal("decimal(18,2)", fee.GetColumnType());
            Assert.Equal(18, fee.GetPrecision());
            Assert.Equal(2, fee.GetScale());
            Assert.Null(fee.GetDefaultValue());
            Assert.Null(fee.GetDefaultValueSql());
            Assert.Equal(ValueGenerated.Never, fee.ValueGenerated);
            Assert.Equal("[DeliveryFee] IS NULL OR [DeliveryFee] BETWEEN 0 AND 99.99", constraint.Sql);
            Assert.Null(new Restaurant().DeliveryFee);
        }

        [Fact]
        public void RestaurantOwner_IsOptionalManyToOneWithNonuniqueNonclusteredIndex()
        {
            using var context = CreateContext();
            var model = context.GetService<IDesignTimeModel>().Model;
            var restaurant = model.FindEntityType(typeof(Restaurant))!;
            var user = model.FindEntityType(typeof(ApplicationUser))!;
            var ownerId = restaurant.FindProperty(nameof(Restaurant.OwnerId))!;
            var owner = restaurant.FindNavigation(nameof(Restaurant.Owner))!;
            var ownedRestaurants = user.FindNavigation(nameof(ApplicationUser.OwnedRestaurants))!;
            var index = restaurant.FindIndex(new[] { ownerId })!;

            Assert.True(ownerId.IsNullable);
            Assert.Equal(450, ownerId.GetMaxLength());
            Assert.Equal("nvarchar(450)", ownerId.GetColumnType());
            Assert.Null(ownerId.GetDefaultValue());
            Assert.Null(ownerId.GetDefaultValueSql());
            Assert.Equal(ValueGenerated.Never, ownerId.ValueGenerated);
            Assert.Equal("FK_Restaurant_AspNetUsers_OwnerId", owner.ForeignKey.GetConstraintName());
            Assert.Equal(DeleteBehavior.NoAction, owner.ForeignKey.DeleteBehavior);
            Assert.False(owner.ForeignKey.IsRequired);
            Assert.False(owner.ForeignKey.IsUnique);
            Assert.Same(user, owner.ForeignKey.PrincipalEntityType);
            Assert.Equal(nameof(ApplicationUser.Id), Assert.Single(owner.ForeignKey.PrincipalKey.Properties).Name);
            Assert.Same(owner.ForeignKey, ownedRestaurants.ForeignKey);
            Assert.True(ownedRestaurants.IsCollection);
            Assert.Equal("IX_Restaurant_OwnerId", index.GetDatabaseName());
            Assert.False(index.IsUnique);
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
            var ticket = context.Model.FindEntityType(typeof(SupportTicket))!;
            var created = user.FindNavigation(nameof(ApplicationUser.CreatedSupportTickets))!.ForeignKey;
            var assigned = user.FindNavigation(nameof(ApplicationUser.AssignedSupportTickets))!.ForeignKey;
            Assert.Same(ticket.FindNavigation(nameof(SupportTicket.CreatedByUser))!.ForeignKey, created);
            Assert.Same(ticket.FindNavigation(nameof(SupportTicket.AssignedAdmin))!.ForeignKey, assigned);
            Assert.NotSame(created, assigned);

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
            Assert.False(context.Model.FindEntityType(typeof(Review))!
                .FindNavigation(nameof(Review.Reply))!.ForeignKey.IsRequiredDependent);
        }
    }
}
