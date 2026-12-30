using DishDrop.Core.Services.Catalog;
using DishDrop.Core.Services.Cart;
using DishDrop.Core.Services.Checkout;
using DishDrop.Core.Services.Orders;
using DishDrop.Web.Services;
using DishDrop.Core.Services.Accounts;
using DishDrop.Core.Services.Restaurants;
using DishDrop.Web.Security;
using DishDrop.Data;
using DishDrop.Data.Entities;
using DishDrop.Data.Seeding;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DishDrop.Web
{
    public partial class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Connection string 'DefaultConnection' is missing or empty.");
            }

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services
                .AddDefaultIdentity<ApplicationUser>(options =>
                {
                    options.SignIn.RequireConfirmedAccount = false;
                    options.SignIn.RequireConfirmedEmail = false;
                    options.Password.RequiredLength = 8;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireDigit = true;
                    options.Password.RequireNonAlphanumeric = false;
                    options.User.RequireUniqueEmail = true;
                    // Public usernames are server-validated emails, not a separate restricted handle.
                    options.User.AllowedUserNameCharacters = string.Empty;
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddSignInManager<ActiveAccountSignInManager>();

            builder.Services.AddControllersWithViews();
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30);
                options.Cookie.Name = ".DishDrop.Browsing";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.IsEssential = false;
                // The isolated HTTP visual-test host has no TLS; real environments require HTTPS.
                options.Cookie.SecurePolicy = builder.Environment.IsEnvironment("Testing")
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;
            });
            builder.Services.AddScoped<IPublicCatalogService, PublicCatalogService>();
            builder.Services.AddScoped<ICartService, CartService>();
            builder.Services.AddScoped<ICheckoutService, CheckoutService>();
            builder.Services.AddScoped<ICustomerOrderService, CustomerOrderService>();
            builder.Services.AddScoped<IRestaurantOrderService, RestaurantOrderService>();
            builder.Services.AddScoped<BrowsingLocationService>();
            builder.Services.AddScoped<DatabaseSeeder>();
            builder.Services.AddScoped<IAccountService, AccountService>();
            builder.Services.AddScoped<ICustomerAddressService, CustomerAddressService>();
            builder.Services.AddScoped<IRestaurantApplicationService, RestaurantApplicationService>();
            builder.Services.AddScoped<IRestaurantManagementService, RestaurantManagementService>();
            builder.Services.AddScoped<IRestaurantMenuService, RestaurantMenuService>();

            var app = builder.Build();

            // Seeding is opt-in and never applies migrations.
            // No HTTP server is started in this mode.
            if (args.Contains("--seed-reference") || args.Contains("--seed-demo") || args.Contains("--seed-roles"))
            {
                var demo = args.Contains("--seed-demo");
                if (demo && !(app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing")))
                {
                    throw new InvalidOperationException("Demo seeding is allowed only in Development or Testing.");
                }

                await using var scope = app.Services.CreateAsyncScope();
                var password = builder.Configuration["Seed:DemoPassword"];

                var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
                if (args.Contains("--seed-roles"))
                {
                    await seeder.SeedRolesAsync();
                }
                else
                {
                    await seeder.SeedAsync(demo, password);
                }

                Console.WriteLine(demo && string.IsNullOrWhiteSpace(password)
                    ? "Reference seed complete. Demo users skipped: Seed:DemoPassword is not configured."
                    : "Requested seed complete.");

                return;
            }

            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseSession();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=RestaurantApplications}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.MapRazorPages()
                .WithStaticAssets();

            await app.RunAsync();
        }
    }
}
