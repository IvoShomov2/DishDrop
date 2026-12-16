using DishDrop.Core.DTOs.Restaurants;
using DishDrop.Core.Services.Restaurants;
using DishDrop.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DishDrop.IntegrationTests
{
    [Trait("Category", "NoDatabase")]
    public class ServiceValidationTests
    {
        [Fact]
        public void PersistenceModel_HasNoPendingChangesAgainstExistingSnapshot()
        {
            using var factory = new TestApplicationFactory();
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            Assert.False(db.Database.HasPendingModelChanges());
        }

        [Theory]
        [InlineData("Name", -1)]
        [InlineData("Name", 0)]
        [InlineData("Name", 1)]
        [InlineData("Name", 101)]
        [InlineData("Description", -1)]
        [InlineData("Description", 9)]
        [InlineData("Description", 1001)]
        [InlineData("Address", -1)]
        [InlineData("Address", 0)]
        [InlineData("Address", 301)]
        [InlineData("PhoneNumber", -1)]
        [InlineData("PhoneNumber", 0)]
        [InlineData("PhoneNumber", 31)]
        public async Task InvalidText_IsRejectedByAllRestaurantInputOperationsWithoutDatabaseAccess(string field, int length)
        {
            var input = ValidApplication();
            var value = length < 0 ? null! : new string('1', length);
            switch (field)
            {
                case "Name": input.Name = value; break;
                case "Description": input.Description = value; break;
                case "Address": input.Address = value; break;
                case "PhoneNumber": input.PhoneNumber = value; break;
            }

            await AssertRejectedWithoutDatabaseAsync(input);
        }

        [Theory]
        [InlineData("123456")]
        [InlineData("1234567890123456")]
        [InlineData("letters1234567")]
        [InlineData("123+4567")]
        [InlineData("   ")]
        public async Task InvalidPhone_IsRejectedWithoutMvcOrDatabaseAccess(string phone)
        {
            var input = ValidApplication();
            input.PhoneNumber = phone;

            await AssertRejectedWithoutDatabaseAsync(input);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("-0.01")]
        [InlineData("100")]
        [InlineData("1.001")]
        public async Task InvalidFee_IsRejectedWithoutMvcOrDatabaseAccess(string? fee)
        {
            var input = ValidApplication();
            input.DeliveryFee = fee == null
                ? null
                : decimal.Parse(fee, System.Globalization.CultureInfo.InvariantCulture);

            await AssertRejectedWithoutDatabaseAsync(input);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task InvalidDistrictId_IsRejectedWithoutMvcOrDatabaseAccess(int districtId)
        {
            var input = ValidApplication();
            input.DeliveryAreaId = districtId;

            await AssertRejectedWithoutDatabaseAsync(input);
        }

        [Theory]
        [InlineData("javascript:alert(1)")]
        [InlineData("/relative.png")]
        public async Task InvalidInformationImage_IsRejectedBeforeAnyDatabaseOperation(string image)
        {
            await using var factory = new TestApplicationFactory();
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRestaurantManagementService>();
            var information = ValidInformation(ValidApplication());
            information.ImageUrl = image;

            var result = await service.SaveInformationAsync("owner", 1, "version", information);

            Assert.False(result.Succeeded);
            Assert.NotEmpty(result.Error!);
        }

        [Fact]
        public async Task UnknownDatabaseFailures_AreRethrownInsteadOfReportedAsBusinessConflicts()
        {
            await using var factory = new TestApplicationFactory();
            await using var scope = factory.Services.CreateAsyncScope();
            var applications = scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>();
            var management = scope.ServiceProvider.GetRequiredService<IRestaurantManagementService>();
            var menu = scope.ServiceProvider.GetRequiredService<IRestaurantMenuService>();

            // The test host's interceptor deliberately refuses SQL access. It is not a controlled SQL failure.
            var applicationError = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                applications.SubmitApplicationAsync("owner", ValidApplication()));
            var managementError = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                management.SaveInformationAsync("owner", 1, "version", ValidInformation(ValidApplication())));
            var menuError = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                menu.CreateCategoryAsync("owner", new MenuCategoryInputDto { Name = "Valid category" }));

            Assert.Contains("must not open a database connection", applicationError.Message);
            Assert.Contains("must not open a database connection", managementError.Message);
            Assert.Contains("must not open a database connection", menuError.Message);
        }

        private static async Task AssertRejectedWithoutDatabaseAsync(RestaurantApplicationInputDto input)
        {
            await using var factory = new TestApplicationFactory();
            await using var scope = factory.Services.CreateAsyncScope();
            var applications = scope.ServiceProvider.GetRequiredService<IRestaurantApplicationService>();
            var management = scope.ServiceProvider.GetRequiredService<IRestaurantManagementService>();

            var submitted = await applications.SubmitApplicationAsync("owner", input);
            var resubmitted = await applications.ResubmitApplicationAsync("owner", 1, "version", input);
            var information = await management.SaveInformationAsync("owner", 1, "version", ValidInformation(input));

            Assert.False(submitted.Succeeded);
            Assert.False(resubmitted.Succeeded);
            Assert.False(information.Succeeded);
            Assert.NotEmpty(submitted.Error!);
            Assert.NotEmpty(resubmitted.Error!);
            Assert.NotEmpty(information.Error!);
        }

        private static RestaurantApplicationInputDto ValidApplication()
        {
            return new RestaurantApplicationInputDto
            {
                Name = "Synthetic restaurant",
                Description = "Synthetic restaurant description",
                Address = "Synthetic address 12",
                PhoneNumber = "+359 88-123-4567",
                DeliveryAreaId = 1,
                DeliveryFee = 2.50m
            };
        }

        private static RestaurantInformationDto ValidInformation(RestaurantApplicationInputDto input)
        {
            return new RestaurantInformationDto
            {
                Name = input.Name,
                Description = input.Description,
                Address = input.Address,
                PhoneNumber = input.PhoneNumber,
                DeliveryAreaId = input.DeliveryAreaId,
                DeliveryFee = input.DeliveryFee
            };
        }
    }
}
