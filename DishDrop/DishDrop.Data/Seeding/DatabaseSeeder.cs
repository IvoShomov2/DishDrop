using System.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DishDrop.Data.Seeding
{
    /// <summary>Explicit additive seed; never migrates, deletes or resets existing passwords.</summary>
    public sealed class DatabaseSeeder
    {
        private const string DemoSeedReason = "Изрично demo seeding";
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> users;
        private readonly RoleManager<IdentityRole> roles;

        // Verified against Sofia Municipality's official district directory:
        // https://sopf.sofia.bg/bg/web/mayor-of-sofia/regions-in-sofia
        private static readonly string[] Districts =
        {
            "Банкя", "Витоша", "Връбница", "Възраждане", "Изгрев", "Илинден", "Искър",
            "Красна поляна", "Красно село", "Кремиковци", "Лозенец", "Люлин", "Младост",
            "Надежда", "Нови Искър", "Оборище", "Овча купел", "Панчарево", "Подуяне",
            "Сердика", "Слатина", "Средец", "Студентски", "Триадица"
        };

        public DatabaseSeeder(ApplicationDbContext db, UserManager<ApplicationUser> users,
            RoleManager<IdentityRole> roles)
        {
            this.db = db;
            this.users = users;
            this.roles = roles;
        }

        public async Task SeedAsync(bool includeDemo, string? demoPassword, CancellationToken ct = default)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await SeedRolesAsync(ct);
            foreach (var name in Districts)
            {
                var normalized = name.ToUpperInvariant();
                if (!await db.DeliveryAreas.AnyAsync(a => a.NormalizedName == normalized, ct))
                {
                    db.Add(new DeliveryArea { Name = name, NormalizedName = normalized });
                }
            }
            await db.SaveChangesAsync(ct);
            if (includeDemo && !string.IsNullOrWhiteSpace(demoPassword))
            {
                await SeedDemoAsync(demoPassword, ct);
            }
            await transaction.CommitAsync(ct);
        }

        // Explicit provisioning only: ordinary startup and registration never invoke this.
        public async Task SeedRolesAsync(CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            foreach (var role in RoleNames.All)
            {
                if (!await roles.RoleExistsAsync(role))
                {
                    Ensure(await roles.CreateAsync(new IdentityRole(role)));
                }
            }
        }

        private async Task SeedDemoAsync(string password, CancellationToken ct)
        {
            var specifications = new[]
            {
                (Slug: "demo-garden", Name: "Демо Градина", Owner: "garden-owner"),
                (Slug: "demo-oven", Name: "Демо Пещ", Owner: "oven-owner")
            };
            // Validate every slug collision before creating demo accounts/content.
            foreach (var specification in specifications)
            {
                var existing = await db.Restaurants.SingleOrDefaultAsync(r => r.Slug == specification.Slug, ct);
                if (existing != null)
                {
                    await VerifyDemoRestaurantOwnershipAsync(existing, specification.Owner, ct);
                }
            }
            var customer = await DemoUserAsync("customer", password, RoleNames.Customer);
            var admin = await DemoUserAsync("admin", password, RoleNames.Admin);
            var courierUser = await DemoUserAsync("courier", password, RoleNames.Customer, RoleNames.Courier);
            var area = await db.DeliveryAreas.SingleAsync(a => a.NormalizedName == "СРЕДЕЦ", ct);
            if (!await db.CustomerAddresses.AnyAsync(a => a.UserId == customer.Id, ct))
            {
                db.Add(new CustomerAddress
                {
                    UserId = customer.Id,
                    DeliveryAreaId = area.Id,
                    StreetAddress = "Демонстрационен адрес 10"
                });
            }
            if (!await db.Carts.AnyAsync(c => c.UserId == customer.Id, ct))
            {
                db.Add(new Cart { UserId = customer.Id });
            }
            var courier = await db.CourierProfiles.FindAsync(new object[] { courierUser.Id }, ct);
            if (courier == null)
            {
                courier = new CourierProfile
                {
                    UserId = courierUser.Id,
                    ApprovalStatus = ApprovalStatus.Approved,
                    IsActive = true,
                    IsAvailable = true,
                    VehicleType = VehicleType.Bicycle,
                    ApprovedAtUtc = DateTime.UtcNow
                };
                db.Add(courier);
                db.Add(new CourierApprovalHistory
                {
                    Courier = courier,
                    ToStatus = ApprovalStatus.Approved,
                    ChangedByUserId = admin.Id,
                    ChangedAtUtc = DateTime.UtcNow,
                    Reason = DemoSeedReason
                });
            }
            if (!await db.CourierDeliveryAreas.AnyAsync(a => a.CourierId == courierUser.Id && a.DeliveryAreaId == area.Id, ct))
            {
                db.Add(new CourierDeliveryArea { Courier = courier, CourierId = courierUser.Id, DeliveryAreaId = area.Id });
            }
            await db.SaveChangesAsync(ct);
            foreach (var specification in specifications)
            {
                var owner = await DemoUserAsync(specification.Owner, password, RoleNames.Customer, RoleNames.Restaurant);
                var restaurant = await db.Restaurants.SingleOrDefaultAsync(r => r.Slug == specification.Slug, ct);
                if (restaurant == null)
                {
                    if (await db.Restaurants.AnyAsync(r => r.OwnerId == owner.Id, ct))
                    {
                        throw new InvalidOperationException("Demo owner is already associated with another restaurant; no changes committed.");
                    }
                    restaurant = new Restaurant
                    {
                        OwnerId = owner.Id,
                        DeliveryAreaId = area.Id,
                        Name = specification.Name,
                        Slug = specification.Slug,
                        Description = "Измислен ресторант за демонстрация",
                        Address = "Демонстрационен площад 1",
                        PhoneNumber = "+359000000000",
                        ApprovalStatus = ApprovalStatus.Approved,
                        IsAcceptingOrders = true,
                        DeliveryFee = 2.5m
                    };
                    db.Add(restaurant);
                    db.Add(new RestaurantApprovalHistory
                    {
                        Restaurant = restaurant,
                        ToStatus = ApprovalStatus.Approved,
                        ChangedByUserId = admin.Id,
                        ChangedAtUtc = DateTime.UtcNow,
                        Reason = DemoSeedReason
                    });
                    db.Add(new RestaurantWorkingPeriod
                    {
                        Restaurant = restaurant,
                        DayOfWeek = DayOfWeek.Monday,
                        OpensAt = new TimeOnly(10, 0),
                        ClosesAt = new TimeOnly(22, 0)
                    });
                    db.Add(new RestaurantDeliveryArea { Restaurant = restaurant, DeliveryAreaId = area.Id });
                    var category = new MenuCategory { Restaurant = restaurant, Name = "Основни", NormalizedName = "ОСНОВНИ" };
                    db.Add(new Dish
                    {
                        MenuCategory = category,
                        Name = "Зеленчукова пица",
                        Description = "Демо ястие. Съдържа глутен и мляко.",
                        Price = 9m,
                        PortionText = "350 г"
                    });
                }
                // A verified existing demo restaurant and its edited catalog are never overwritten.
                await db.SaveChangesAsync(ct);
            }
        }

        private async Task VerifyDemoRestaurantOwnershipAsync(Restaurant restaurant, string ownerHandle, CancellationToken ct)
        {
            var ownerId = DemoUserId(ownerHandle);
            var adminId = DemoUserId("admin");
            var ownerEmail = users.NormalizeEmail(ownerHandle + "@example.com");
            var adminEmail = users.NormalizeEmail("admin@example.com");
            var hasDemoOwner = restaurant.OwnerId == ownerId && await db.Users.AnyAsync(u => u.Id == ownerId
                && u.NormalizedEmail == ownerEmail && u.NormalizedUserName == ownerEmail, ct);
            var hasSeedCreationHistory = await db.RestaurantApprovalHistories.AnyAsync(h => h.RestaurantId == restaurant.Id
                && h.FromStatus == null && h.ToStatus == ApprovalStatus.Approved && h.ChangedByUserId == adminId
                && h.ChangedByUser.NormalizedEmail == adminEmail && h.ChangedByUser.NormalizedUserName == adminEmail
                && h.Reason == DemoSeedReason, ct);
            if (!hasDemoOwner || !hasSeedCreationHistory)
            {
                throw new InvalidOperationException($"Demo seeding stopped: restaurant '{restaurant.Slug}' already exists, "
                    + "but its demo ownership and seed creation history cannot be verified. No seed changes were committed.");
            }
        }

        private async Task<ApplicationUser> DemoUserAsync(string handle, string password, params string[] expectedRoles)
        {
            var id = DemoUserId(handle);
            var email = handle + "@example.com";
            var user = await users.FindByIdAsync(id);
            var collision = await users.FindByEmailAsync(email) ?? await users.FindByNameAsync(email);
            if (user != null)
            {
                if (user.NormalizedEmail != users.NormalizeEmail(email) || user.NormalizedUserName != users.NormalizeName(email)
                    || (collision != null && collision.Id != id)
                    || !(await users.GetRolesAsync(user)).OrderBy(r => r).SequenceEqual(expectedRoles.OrderBy(r => r)))
                {
                    throw new InvalidOperationException("Demo account identity or role collision; no changes committed.");
                }
                return user;
            }
            if (collision != null)
            {
                throw new InvalidOperationException("Demo account email/name is already used by another account; no changes committed.");
            }
            user = new ApplicationUser
            {
                Id = id,
                UserName = email,
                Email = email,
                FirstName = "Демо",
                LastName = "Потребител",
                EmailConfirmed = true
            };
            Ensure(await users.CreateAsync(user, password));
            Ensure(await users.AddToRolesAsync(user, expectedRoles));
            return user;
        }

        private static string DemoUserId(string handle)
        {
            return "dishdrop-demo-" + handle;
        }

        private static void Ensure(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException("Demo identity operation failed; no seed changes committed: "
                    + string.Join("; ", result.Errors.Select(e => e.Code)));
            }
        }
    }
}
