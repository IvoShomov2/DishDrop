using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;

namespace DishDrop.IntegrationTests
{
    [Trait("Category", "NoDatabase")]
    public class IdentityPageTests
    {
        [Theory]
        [InlineData("/Identity/Account/Login", "Login")]
        [InlineData("/Identity/Account/Register", "Input.FirstName")]
        public async Task IdentityPages_OpenWithApplicationUser(string path, string expected)
        {
            await using var factory = new TestApplicationFactory();
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
            using var response = await client.GetAsync(path);
            response.EnsureSuccessStatusCode();
            Assert.Contains(expected, await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task Manage_RequiresAuthentication()
        {
            await using var factory = new TestApplicationFactory();
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
            using var response = await client.GetAsync("/Identity/Account/Manage");
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Identity/Account/Login", response.Headers.Location!.ToString());
        }
        [Fact]
        public async Task AuthenticationOptionsAndNativeValidation_MatchApprovedRulesWithoutDatabaseAccess()
        {
            await using var factory = new TestApplicationFactory();
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
            var options = factory.Services.GetRequiredService<IOptions<IdentityOptions>>().Value;
            Assert.False(options.SignIn.RequireConfirmedAccount); Assert.False(options.SignIn.RequireConfirmedEmail);
            Assert.False(options.SignIn.RequireConfirmedPhoneNumber); Assert.True(options.User.RequireUniqueEmail);
            Assert.Equal(string.Empty, options.User.AllowedUserNameCharacters);
            Assert.Equal(8, options.Password.RequiredLength); Assert.True(options.Password.RequireUppercase);
            Assert.True(options.Password.RequireLowercase); Assert.True(options.Password.RequireDigit); Assert.False(options.Password.RequireNonAlphanumeric);
            Assert.True(options.Lockout.AllowedForNewUsers); Assert.Equal(5, options.Lockout.MaxFailedAccessAttempts);
            var html = await client.GetStringAsync("/Identity/Account/Register");
            Assert.Contains("data-val-length-min=\"2\"", html); Assert.Contains("data-val-length-max=\"50\"", html);
            Assert.Contains("data-val-length-max=\"254\"", html); Assert.Contains("data-val-length-min=\"8\"", html);
            Assert.Contains("data-val-length-max=\"100\"", html); Assert.Contains("data-val-regex-pattern=", html);
            Assert.Contains("data-val-equalto-other=\"*.Password\"", html);
            Assert.DoesNotContain("ForgotPassword", html); Assert.DoesNotContain("ExternalLogin", html);
            Assert.Matches(@"authentication(?:\.[^""/]+)?\.css", html); Assert.DoesNotContain("authentication-validation", html);
            Assert.DoesNotMatch(@"<script\b[^>]*\bsrc=""[^""]*jquery\.validate", html);
            Assert.Contains("minlength=\"2\"", html);
        }

        [Theory]
        [InlineData("/Identity/Account/Login")]
        [InlineData("/Identity/Account/Register")]
        public async Task AuthenticationPosts_RejectMissingAntiforgeryBeforeDatabaseAccess(string path)
        {
            await using var factory = new TestApplicationFactory();
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
            using var response = await client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string>()));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }
}
