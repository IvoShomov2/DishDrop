using DishDrop.Data;
using DishDrop.Core.Services.Catalog;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace DishDrop.IntegrationTests;

[Trait("Category", "NoDatabase")]
public class HomePageTests
{
    [Fact]
    public async Task HomePage_ReturnsAddressFirstJourney_WithoutDatabaseAccess()
    {
        await using var factory = new TestApplicationFactory();
        await using var homeFactory = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IPublicCatalogService>();
            services.AddScoped<IPublicCatalogService, HomeDistrictCatalog>();
        }));
        using var client = homeFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/");

        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var heading = System.Text.RegularExpressions.Regex.Match(html, "<h1[^>]*>(.*?)</h1>", System.Text.RegularExpressions.RegexOptions.Singleline).Groups[1].Value;
        var headingText = System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(heading, "<[^>]+>", " "));
        Assert.Equal("Great food. Delivered.", System.Text.RegularExpressions.Regex.Replace(headingText, @"\s+", " ").Trim());
        Assert.Contains("Find food", System.Net.WebUtility.HtmlDecode(html));
        Assert.Contains("/Restaurants/Location", html);
        Assert.Contains("Synthetic district", html);
        Assert.Contains("name=\"StreetAddress\"", html);
        Assert.Contains("name=\"DistrictId\"", html);
        Assert.DoesNotContain("Welcome", html);
    }

    [Fact]
    public async Task TestHost_UsesOwnConfigurationWithoutSecretsAndBlocksDatabaseConnections()
    {
        await using var factory = new TestApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        Assert.Equal("Testing", services.GetRequiredService<IHostEnvironment>().EnvironmentName);

        var configuration = services.GetRequiredService<IConfiguration>();
        var root = Assert.IsAssignableFrom<IConfigurationRoot>(configuration);
        Assert.DoesNotContain(root.Providers.OfType<JsonConfigurationProvider>(),
            provider => Path.GetFileName(provider.Source.Path) == "secrets.json");
        Assert.Equal("DishDropHttpTests",
            new SqlConnectionStringBuilder(configuration.GetConnectionString("DefaultConnection")).InitialCatalog);

        var db = services.GetRequiredService<ApplicationDbContext>();
        var synchronous = Assert.Throws<InvalidOperationException>(() => db.Database.OpenConnection());
        Assert.Contains("must not open a database connection", synchronous.Message);
        var asynchronous = await Assert.ThrowsAsync<InvalidOperationException>(() => db.Database.OpenConnectionAsync());
        Assert.Contains("must not open a database connection", asynchronous.Message);
    }
}
