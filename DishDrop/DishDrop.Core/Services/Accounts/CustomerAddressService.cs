using DishDrop.Core.DTOs.Accounts;
using DishDrop.Data;
using DishDrop.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DishDrop.Core.Services.Accounts
{
    public class CustomerAddressService : ICustomerAddressService
    {
        private readonly ApplicationDbContext db;
        private readonly IAccountService accounts;

        public CustomerAddressService(ApplicationDbContext db, IAccountService accounts)
        {
            this.db = db;
            this.accounts = accounts;
        }

        public async Task<List<CustomerAddressDto>> GetAddressesAsync(string userId)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return new List<CustomerAddressDto>();
            }
            return await db.CustomerAddresses.AsNoTracking()
                .Where(address => address.UserId == userId)
                .OrderBy(address => address.Id)
                .Select(address => new CustomerAddressDto
                {
                    Id = address.Id,
                    DeliveryAreaId = address.DeliveryAreaId,
                    DistrictName = address.DeliveryArea.Name,
                    IsDistrictActive = address.DeliveryArea.IsActive,
                    StreetAddress = address.StreetAddress,
                    Entrance = address.Entrance,
                    Floor = address.Floor,
                    Apartment = address.Apartment,
                    DeliveryInstructions = address.DeliveryInstructions
                })
                .ToListAsync();
        }

        public async Task<CustomerAddressDto?> GetAddressAsync(string userId, int id)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return null;
            }
            return await db.CustomerAddresses.AsNoTracking()
                .Where(address => address.Id == id && address.UserId == userId)
                .Select(address => new CustomerAddressDto
                {
                    Id = address.Id,
                    DeliveryAreaId = address.DeliveryAreaId,
                    DistrictName = address.DeliveryArea.Name,
                    IsDistrictActive = address.DeliveryArea.IsActive,
                    StreetAddress = address.StreetAddress,
                    Entrance = address.Entrance,
                    Floor = address.Floor,
                    Apartment = address.Apartment,
                    DeliveryInstructions = address.DeliveryInstructions
                })
                .SingleOrDefaultAsync();
        }

        public async Task<string?> StageAddressAsync(string userId, CustomerAddressInputDto input)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return "You cannot manage customer addresses.";
            }
            var error = await ValidateAddressAsync(input);
            if (error != null)
            {
                return error;
            }
            db.CustomerAddresses.Add(new CustomerAddress
            {
                UserId = userId,
                DeliveryAreaId = input.DeliveryAreaId,
                StreetAddress = input.StreetAddress,
                Entrance = input.Entrance,
                Floor = input.Floor,
                Apartment = input.Apartment,
                DeliveryInstructions = input.DeliveryInstructions
            });
            return null;
        }

        public async Task<string?> AddAddressAsync(string userId, CustomerAddressInputDto input)
        {
            var error = await StageAddressAsync(userId, input);
            if (error != null)
            {
                return error;
            }

            try
            {
                await db.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateException)
            {
                return "Address was not saved. Check the details and try again.";
            }
        }

        public async Task<string?> EditAddressAsync(string userId, int id, CustomerAddressInputDto input)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return "You cannot manage customer addresses.";
            }
            var address = await db.CustomerAddresses.SingleOrDefaultAsync(address => address.Id == id && address.UserId == userId);
            if (address == null)
            {
                return "Address not found. Reload the page.";
            }
            var error = await ValidateAddressAsync(input);
            if (error != null)
            {
                return error;
            }
            address.DeliveryAreaId = input.DeliveryAreaId;
            address.StreetAddress = input.StreetAddress;
            address.Entrance = input.Entrance;
            address.Floor = input.Floor;
            address.Apartment = input.Apartment;
            address.DeliveryInstructions = input.DeliveryInstructions;
            try
            {
                await db.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateException)
            {
                return "Address was not saved. Reload the page and try again.";
            }
        }

        public async Task<string?> DeleteAddressAsync(string userId, int id)
        {
            if (!await accounts.IsEligibleCustomerAsync(userId))
            {
                return "You cannot manage customer addresses.";
            }
            var address = await db.CustomerAddresses.SingleOrDefaultAsync(address => address.Id == id && address.UserId == userId);
            if (address == null)
            {
                return "Address not found. Reload the page.";
            }
            db.CustomerAddresses.Remove(address);
            try
            {
                await db.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateException)
            {
                return "Address was not deleted. Reload the page and try again.";
            }
        }

        public async Task<string?> ValidateAddressAsync(CustomerAddressInputDto input)
        {
            input.StreetAddress = input.StreetAddress?.Trim() ?? "";
            input.Entrance = string.IsNullOrWhiteSpace(input.Entrance) ? null : input.Entrance.Trim();
            input.Floor = string.IsNullOrWhiteSpace(input.Floor) ? null : input.Floor.Trim();
            input.Apartment = string.IsNullOrWhiteSpace(input.Apartment) ? null : input.Apartment.Trim();
            input.DeliveryInstructions = string.IsNullOrWhiteSpace(input.DeliveryInstructions) ? null : input.DeliveryInstructions.Trim();
            if (input.StreetAddress.Length < 5 || input.StreetAddress.Length > DataConstants.CustomerAddress.StreetAddressMaxLength)
            {
                return "Street and number must be 5 to 200 characters.";
            }
            if (input.Entrance?.Length > DataConstants.CustomerAddress.EntranceMaxLength
                || input.Floor?.Length > DataConstants.CustomerAddress.FloorMaxLength
                || input.Apartment?.Length > DataConstants.CustomerAddress.ApartmentMaxLength
                || input.DeliveryInstructions?.Length > DataConstants.CustomerAddress.DeliveryInstructionsMaxLength)
            {
                return "Entrance, floor and apartment are limited to 20 characters, and instructions to 500 characters.";
            }
            if (!await db.DeliveryAreas.AnyAsync(area => area.Id == input.DeliveryAreaId && area.IsActive))
            {
                return "Choose an active Sofia district.";
            }
            return null;
        }
    }
}
