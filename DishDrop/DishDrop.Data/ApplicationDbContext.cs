using DishDrop.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DishDrop.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<DeliveryArea> DeliveryAreas { get; set; } = null!;

        public DbSet<CustomerAddress> CustomerAddresses { get; set; } = null!;

        public DbSet<Restaurant> Restaurants { get; set; } = null!;

        public DbSet<RestaurantWorkingPeriod> RestaurantWorkingPeriods { get; set; } = null!;

        public DbSet<RestaurantDeliveryArea> RestaurantDeliveryAreas { get; set; } = null!;

        public DbSet<CourierProfile> CourierProfiles { get; set; } = null!;

        public DbSet<CourierDeliveryArea> CourierDeliveryAreas { get; set; } = null!;

        public DbSet<RestaurantApprovalHistory> RestaurantApprovalHistories { get; set; } = null!;

        public DbSet<CourierApprovalHistory> CourierApprovalHistories { get; set; } = null!;

        public DbSet<MenuCategory> MenuCategories { get; set; } = null!;

        public DbSet<Dish> Dishes { get; set; } = null!;

        public DbSet<Cart> Carts { get; set; } = null!;

        public DbSet<CartItem> CartItems { get; set; } = null!;

        public DbSet<Order> Orders { get; set; } = null!;

        public DbSet<OrderDeliveryAddress> OrderDeliveryAddresses { get; set; } = null!;

        public DbSet<OrderItem> OrderItems { get; set; } = null!;

        public DbSet<OrderStatusHistory> OrderStatusHistories { get; set; } = null!;

        public DbSet<Payment> Payments { get; set; } = null!;

        public DbSet<Delivery> Deliveries { get; set; } = null!;

        public DbSet<DeliveryAssignmentHistory> DeliveryAssignmentHistories { get; set; } = null!;

        public DbSet<DeliveryStatusHistory> DeliveryStatusHistories { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Identity: preserve key lengths, defaults, email uniqueness and existing Cascade links.
            builder.Entity<IdentityUserLogin<string>>()
                .Property(l => l.LoginProvider)
                .HasMaxLength(DataConstants.Identity.LoginProviderMaxLength);

            builder.Entity<IdentityUserLogin<string>>()
                .Property(l => l.ProviderKey)
                .HasMaxLength(DataConstants.Identity.ProviderKeyMaxLength);

            builder.Entity<IdentityUserToken<string>>()
                .Property(t => t.LoginProvider)
                .HasMaxLength(DataConstants.Identity.LoginProviderMaxLength);

            builder.Entity<IdentityUserToken<string>>()
                .Property(t => t.Name)
                .HasMaxLength(DataConstants.Identity.TokenNameMaxLength);

            builder.Entity<ApplicationUser>()
                .Property(u => u.CreatedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Entity<ApplicationUser>()
                .Property(u => u.FirstName)
                .HasDefaultValue("");

            builder.Entity<ApplicationUser>()
                .Property(u => u.LastName)
                .HasDefaultValue("");

            builder.Entity<ApplicationUser>()
                .Property(u => u.IsActive)
                .HasDefaultValue(true);

            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.NormalizedEmail)
                .HasDatabaseName("EmailIndex")
                .IsUnique()
                .HasFilter(DataConstants.ApplicationUser.NonemptyEmailFilter);

            builder.Entity<IdentityUserClaim<string>>()
                .HasOne<ApplicationUser>()
                .WithMany(u => u.UserClaims)
                .HasForeignKey(c => c.UserId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<IdentityUserLogin<string>>()
                .HasOne<ApplicationUser>()
                .WithMany(u => u.UserLogins)
                .HasForeignKey(l => l.UserId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<IdentityUserToken<string>>()
                .HasOne<ApplicationUser>()
                .WithMany(u => u.UserTokens)
                .HasForeignKey(t => t.UserId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<IdentityUserRole<string>>()
                .HasOne<ApplicationUser>()
                .WithMany(u => u.UserRoles)
                .HasForeignKey(ur => ur.UserId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            // Geography, addresses, restaurants, schedules and couriers.

            builder.Entity<CustomerAddress>()
                .HasOne(a => a.User)
                .WithMany(u => u.CustomerAddresses)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<CustomerAddress>()
                .HasOne(a => a.DeliveryArea)
                .WithMany(u => u.CustomerAddresses)
                .HasForeignKey(a => a.DeliveryAreaId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Restaurant>()
                .HasIndex(r => r.Slug)
                .IsUnique();

            builder.Entity<Restaurant>()
                .HasOne(r => r.Owner)
                .WithOne(u => u.OwnedRestaurant)
                .HasForeignKey<Restaurant>(r => r.OwnerId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Restaurant>()
                .HasIndex(r => r.OwnerId)
                .HasDatabaseName("IX_Restaurant_OwnerId")
                .IsUnique()
                .IsClustered(false);

            builder.Entity<Restaurant>()
                .ToTable(t => t.HasCheckConstraint("CK_Restaurant_DeliveryFee", DataConstants.Restaurant.DeliveryFeeCheckSql));

            builder.Entity<Restaurant>()
                .ToTable(t => t.HasCheckConstraint("CK_Restaurant_ApprovalStatus", DataConstants.Restaurant.ApprovalStatusCheckSql));

            builder.Entity<RestaurantWorkingPeriod>()
                .HasOne(p => p.Restaurant)
                .WithMany(r => r.WorkingPeriods)
                .HasForeignKey(p => p.RestaurantId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<RestaurantWorkingPeriod>()
                .HasIndex(p => new { p.RestaurantId, p.DayOfWeek })
                .IsUnique();

            builder.Entity<RestaurantWorkingPeriod>()
                .ToTable(t => t.HasCheckConstraint("CK_RestaurantWorkingPeriod_Period", DataConstants.RestaurantWorkingPeriod.PeriodCheckSql));

            builder.Entity<RestaurantWorkingPeriod>()
                .ToTable(t => t.HasCheckConstraint("CK_RestaurantWorkingPeriod_DayOfWeek", DataConstants.RestaurantWorkingPeriod.DayOfWeekCheckSql));

            builder.Entity<RestaurantDeliveryArea>()
                .HasKey(a => new { a.RestaurantId, a.DeliveryAreaId });

            builder.Entity<RestaurantDeliveryArea>()
                .HasOne(a => a.Restaurant)
                .WithMany(r => r.RestaurantDeliveryAreas)
                .HasForeignKey(a => a.RestaurantId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<RestaurantDeliveryArea>()
                .HasOne(a => a.DeliveryArea)
                .WithMany(r => r.RestaurantDeliveryAreas)
                .HasForeignKey(a => a.DeliveryAreaId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<CourierProfile>()
                .HasOne(c => c.User)
                .WithOne(u => u.CourierProfile)
                .HasForeignKey<CourierProfile>(c => c.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<CourierProfile>()
                .ToTable(t => t.HasCheckConstraint("CK_CourierProfile_ApprovalStatus", DataConstants.CourierProfile.ApprovalStatusCheckSql));

            builder.Entity<CourierProfile>()
                .ToTable(t => t.HasCheckConstraint("CK_CourierProfile_VehicleType", DataConstants.CourierProfile.VehicleTypeCheckSql));

            builder.Entity<CourierDeliveryArea>()
                .HasKey(a => new { a.CourierId, a.DeliveryAreaId })
                .IsClustered(false);

            builder.Entity<CourierDeliveryArea>()
                .HasOne(a => a.Courier)
                .WithMany(c => c.DeliveryAreas)
                .HasForeignKey(a => a.CourierId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<CourierDeliveryArea>()
                .HasOne(a => a.DeliveryArea)
                .WithMany(a => a.CourierDeliveryAreas)
                .HasForeignKey(a => a.DeliveryAreaId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<RestaurantApprovalHistory>()
                .HasOne(h => h.Restaurant)
                .WithMany(r => r.ApprovalHistory)
                .HasForeignKey(h => h.RestaurantId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<RestaurantApprovalHistory>()
                .HasOne(h => h.ChangedByUser)
                .WithMany(u => u.RestaurantApprovalChanges)
                .HasForeignKey(h => h.ChangedByUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<RestaurantApprovalHistory>()
                .HasIndex(h => new { h.RestaurantId, h.ChangedAtUtc });

            builder.Entity<RestaurantApprovalHistory>()
                .ToTable(t => t.HasCheckConstraint("CK_RestaurantApprovalHistory_FromStatus", DataConstants.RestaurantApprovalHistory.FromStatusCheckSql));

            builder.Entity<RestaurantApprovalHistory>()
                .ToTable(t => t.HasCheckConstraint("CK_RestaurantApprovalHistory_ToStatus", DataConstants.RestaurantApprovalHistory.ToStatusCheckSql));

            builder.Entity<CourierApprovalHistory>()
                .HasOne(h => h.Courier)
                .WithMany(r => r.ApprovalHistory)
                .HasForeignKey(h => h.CourierId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<CourierApprovalHistory>()
                .HasOne(h => h.ChangedByUser)
                .WithMany(u => u.CourierApprovalChanges)
                .HasForeignKey(h => h.ChangedByUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<CourierApprovalHistory>()
                .HasIndex(h => new { h.CourierId, h.ChangedAtUtc });

            builder.Entity<CourierApprovalHistory>()
                .ToTable(t => t.HasCheckConstraint("CK_CourierApprovalHistory_FromStatus", DataConstants.CourierApprovalHistory.FromStatusCheckSql));

            builder.Entity<CourierApprovalHistory>()
                .ToTable(t => t.HasCheckConstraint("CK_CourierApprovalHistory_ToStatus", DataConstants.CourierApprovalHistory.ToStatusCheckSql));

            // Restaurant categories and dishes.

            builder.Entity<MenuCategory>()
                .HasOne(c => c.Restaurant)
                .WithMany(r => r.Categories)
                .HasForeignKey(c => c.RestaurantId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<MenuCategory>()
                .HasIndex(c => new { c.RestaurantId, c.NormalizedName })
                .HasDatabaseName("IX_MenuCategory_RestaurantId_NormalizedName")
                .IsUnique();

            builder.Entity<Dish>()
                .HasOne(d => d.MenuCategory)
                .WithMany(c => c.Dishes)
                .HasForeignKey(d => d.MenuCategoryId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Dish>()
                .HasIndex(d => new { d.MenuCategoryId, d.DisplayOrder });

            // Carts, orders, purchase snapshots and status history.
            builder.Entity<Cart>()
                .HasOne(c => c.User)
                .WithMany(u => u.Carts)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Cart>()
                .HasOne(c => c.Restaurant)
                .WithMany(u => u.Carts)
                .HasForeignKey(c => c.RestaurantId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Cart>()
                .HasIndex(c => c.UserId)
                .IsUnique();

            builder.Entity<CartItem>()
                .HasOne(i => i.Cart)
                .WithMany(c => c.Items)
                .HasForeignKey(i => i.CartId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<CartItem>()
                .ToTable(t => t.HasCheckConstraint("CK_CartItem_Quantity", DataConstants.CartItem.QuantityCheckSql));

            builder.Entity<Order>()
                .HasOne(o => o.Customer)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Order>()
                .HasOne(o => o.Restaurant)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.RestaurantId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Order>()
                .HasIndex(o => o.OrderNumber)
                .IsUnique();

            builder.Entity<Order>()
                .HasIndex(o => o.CheckoutToken)
                .IsUnique();

            builder.Entity<Order>()
                .HasIndex(o => new { o.CustomerId, o.CreatedAtUtc });

            builder.Entity<Order>()
                .HasIndex(o => new { o.RestaurantId, o.Status, o.CreatedAtUtc });

            builder.Entity<Order>()
                .ToTable(t => t.HasCheckConstraint("CK_Order_Amounts", DataConstants.Order.AmountsCheckSql));

            builder.Entity<Order>()
                .ToTable(t => t.HasCheckConstraint("CK_Order_Currency", DataConstants.Order.CurrencyCheckSql));

            builder.Entity<Order>()
                .ToTable(t => t.HasCheckConstraint("CK_Order_Hash", DataConstants.Order.HashCheckSql));

            builder.Entity<Order>()
                .ToTable(t => t.HasCheckConstraint("CK_Order_Status", DataConstants.Order.StatusCheckSql));

            builder.Entity<OrderDeliveryAddress>()
                .HasOne(a => a.Order)
                .WithOne(o => o.DeliveryAddress)
                .HasForeignKey<OrderDeliveryAddress>(a => a.OrderId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<OrderDeliveryAddress>()
                .HasOne(a => a.DeliveryArea)
                .WithMany(a => a.OrderDeliveryAddresses)
                .HasForeignKey(a => a.DeliveryAreaId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<OrderItem>()
                .HasOne(i => i.Order)
                .WithMany(c => c.Items)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<OrderItem>()
                .ToTable(t => t.HasCheckConstraint("CK_OrderItem_Amounts", DataConstants.OrderItem.AmountsCheckSql));

            builder.Entity<OrderItem>()
                .ToTable(t => t.HasCheckConstraint("CK_OrderItem_Quantity", DataConstants.OrderItem.QuantityCheckSql));

            builder.Entity<OrderStatusHistory>()
                .HasOne(h => h.Order)
                .WithMany(o => o.StatusHistory)
                .HasForeignKey(h => h.OrderId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<OrderStatusHistory>()
                .HasOne(h => h.ChangedByUser)
                .WithMany(u => u.OrderStatusChanges)
                .HasForeignKey(h => h.ChangedByUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<OrderStatusHistory>()
                .HasIndex(h => new { h.OrderId, h.ChangedAtUtc });

            builder.Entity<OrderStatusHistory>()
                .ToTable(t => t.HasCheckConstraint("CK_OrderStatusHistory_FromStatus", DataConstants.OrderStatusHistory.FromStatusCheckSql));

            builder.Entity<OrderStatusHistory>()
                .ToTable(t => t.HasCheckConstraint("CK_OrderStatusHistory_ToStatus", DataConstants.OrderStatusHistory.ToStatusCheckSql));

            // Cash payments, deliveries and assignment history.
            builder.Entity<Payment>()
                .HasOne(p => p.Order)
                .WithMany(o => o.Payments)
                .HasForeignKey(p => p.OrderId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Payment>()
                .HasOne(p => p.CollectedByUser)
                .WithMany(u => u.CollectedPayments)
                .HasForeignKey(p => p.CollectedByUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Payment>()
                .HasIndex(p => p.OrderId)
                .IsUnique();

            builder.Entity<Payment>()
                .ToTable(t => t.HasCheckConstraint("CK_Payment_Amount", DataConstants.Payment.AmountCheckSql));

            builder.Entity<Payment>()
                .ToTable(t => t.HasCheckConstraint("CK_Payment_Currency", DataConstants.Payment.CurrencyCheckSql));

            builder.Entity<Payment>()
                .ToTable(t => t.HasCheckConstraint("CK_Payment_Method", DataConstants.Payment.MethodCheckSql));

            builder.Entity<Payment>()
                .ToTable(t => t.HasCheckConstraint("CK_Payment_Status", DataConstants.Payment.StatusCheckSql));

            builder.Entity<Delivery>()
                .HasOne(d => d.Order)
                .WithMany(o => o.Deliveries)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Delivery>()
                .HasOne(d => d.Courier)
                .WithMany(o => o.Deliveries)
                .HasForeignKey(d => d.CourierId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Delivery>()
                .HasOne(d => d.DeliveryArea)
                .WithMany(o => o.Deliveries)
                .HasForeignKey(d => d.DeliveryAreaId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Delivery>()
                .HasIndex(d => d.OrderId)
                .IsUnique();

            builder.Entity<Delivery>()
                .HasIndex(d => d.CourierId)
                .IsUnique()
                .HasFilter(DataConstants.Delivery.ActiveCourierFilter);

            builder.Entity<Delivery>()
                .ToTable(t => t.HasCheckConstraint("CK_Delivery_Courier", DataConstants.Delivery.CourierCheckSql));

            builder.Entity<Delivery>()
                .ToTable(t => t.HasCheckConstraint("CK_Delivery_Status", DataConstants.Delivery.StatusCheckSql));

            builder.Entity<DeliveryAssignmentHistory>()
                .HasOne(h => h.Delivery)
                .WithMany(d => d.AssignmentHistory)
                .HasForeignKey(h => h.DeliveryId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<DeliveryAssignmentHistory>()
                .HasOne(h => h.Courier)
                .WithMany(d => d.AssignmentHistory)
                .HasForeignKey(h => h.CourierId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<DeliveryAssignmentHistory>()
                .HasIndex(h => h.DeliveryId)
                .IsUnique()
                .HasFilter(DataConstants.DeliveryAssignmentHistory.OpenAssignmentFilter);

            builder.Entity<DeliveryAssignmentHistory>()
                .ToTable(t => t.HasCheckConstraint("CK_DeliveryAssignmentHistory_Release", DataConstants.DeliveryAssignmentHistory.ReleaseCheckSql));

            builder.Entity<DeliveryStatusHistory>()
                .HasOne(h => h.Delivery)
                .WithMany(o => o.StatusHistory)
                .HasForeignKey(h => h.DeliveryId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<DeliveryStatusHistory>()
                .HasOne(h => h.ChangedByUser)
                .WithMany(u => u.DeliveryStatusChanges)
                .HasForeignKey(h => h.ChangedByUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<DeliveryStatusHistory>()
                .HasIndex(h => new { h.DeliveryId, h.ChangedAtUtc });

            builder.Entity<DeliveryStatusHistory>()
                .ToTable(t => t.HasCheckConstraint("CK_DeliveryStatusHistory_FromStatus", DataConstants.DeliveryStatusHistory.FromStatusCheckSql));

            builder.Entity<DeliveryStatusHistory>()
                .ToTable(t => t.HasCheckConstraint("CK_DeliveryStatusHistory_ToStatus", DataConstants.DeliveryStatusHistory.ToStatusCheckSql));

            builder.Entity<DeliveryArea>().HasIndex(a => a.NormalizedName).IsUnique();
            builder.Entity<CustomerAddress>().HasIndex(a => a.UserId);
            builder.Entity<ApplicationUser>().Property(u => u.IsBlockPending).HasDefaultValue(false);
            builder.Entity<CourierProfile>().Property(c => c.IsActive).HasDefaultValue(true);

            // Unknown historical actors remain nullable; new actions require actors in services.
            builder.Entity<DeliveryAssignmentHistory>()
                .HasOne(h => h.AssignedByUser)
                .WithMany(u => u.DeliveryClaims)
                .HasForeignKey(h => h.AssignedByUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<DeliveryAssignmentHistory>()
                .HasIndex(h => h.AssignedByUserId)
                .HasDatabaseName("IX_DeliveryAssignmentHistory_AssignedByUserId")
                .IsUnique(false)
                .IsClustered(false);

            builder.Entity<DeliveryAssignmentHistory>()
                .HasOne(h => h.ReleasedByUser)
                .WithMany(u => u.DeliveryReleases)
                .HasForeignKey(h => h.ReleasedByUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<DeliveryAssignmentHistory>()
                .HasIndex(h => h.ReleasedByUserId)
                .HasDatabaseName("IX_DeliveryAssignmentHistory_ReleasedByUserId")
                .IsUnique(false)
                .IsClustered(false);

            builder.Entity<DeliveryAssignmentHistory>()
                .ToTable(t => t.HasCheckConstraint("CK_DeliveryAssignmentHistory_ReleaseActor",
                    DataConstants.DeliveryAssignmentHistory.ReleaseActorCheckSql));

            // Direct item links; historical snapshots keep their original widths.
            builder.Entity<CartItem>()
                .HasOne(i => i.Dish)
                .WithMany(d => d.CartItems)
                .HasForeignKey(i => i.DishId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<CartItem>()
                .HasIndex(i => i.DishId)
                .HasDatabaseName("IX_CartItem_DishId")
                .IsUnique(false);

            builder.Entity<OrderItem>()
                .HasOne(i => i.Dish)
                .WithMany(d => d.OrderItems)
                .HasForeignKey(i => i.DishId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<OrderItem>()
                .HasIndex(i => i.DishId)
                .HasDatabaseName("IX_OrderItem_DishId")
                .IsUnique(false);

            // Physical location is separate from delivery coverage.
            builder.Entity<Restaurant>()
                .HasOne(r => r.DeliveryArea)
                .WithMany(a => a.Restaurants)
                .HasForeignKey(r => r.DeliveryAreaId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Restaurant>()
                .HasIndex(r => r.DeliveryAreaId)
                .HasDatabaseName("IX_Restaurant_DeliveryAreaId")
                .IsUnique(false);

            // Live dish values.
            builder.Entity<Dish>()
                .ToTable(t =>
                {
                    t.HasCheckConstraint("CK_Dish_Price", DataConstants.Dish.PriceCheckSql);
                    t.HasCheckConstraint("CK_Dish_PortionText", DataConstants.Dish.PortionTextCheckSql);
                });
        }
    }
}
