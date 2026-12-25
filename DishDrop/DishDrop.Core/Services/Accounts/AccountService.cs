using DishDrop.Core.DTOs.Accounts;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using DishDrop.Data;
using DishDrop.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DishDrop.Core.Services.Accounts
{
    public class AccountService : IAccountService
    {
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> users;
        private readonly RoleManager<IdentityRole> roles;

        public AccountService(ApplicationDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles)
        {
            this.db = db;
            this.users = users;
            this.roles = roles;
        }

        public async Task<bool> IsEligibleCustomerAsync(string userId)
        {
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == userId);
            if (user == null || !user.IsActive || user.IsBlockPending)
            {
                return false;
            }
            var memberships = await users.GetRolesAsync(user);
            if (!memberships.Contains(RoleNames.Customer) || memberships.Contains(RoleNames.Admin))
            {
                return false;
            }
            if (memberships.Contains(RoleNames.Restaurant) && memberships.Contains(RoleNames.Courier))
            {
                return false;
            }
            foreach (var role in memberships)
            {
                if (role != RoleNames.Customer && role != RoleNames.Restaurant && role != RoleNames.Courier)
                {
                    return false;
                }
            }
            return true;
        }

        public async Task<AccountProfileDto?> GetProfileAsync(string userId)
        {
            return await db.Users.AsNoTracking()
                .Where(user => user.Id == userId && user.IsActive && !user.IsBlockPending)
                .Select(user => new AccountProfileDto
                {
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email ?? "",
                    PhoneNumber = user.PhoneNumber
                })
                .SingleOrDefaultAsync();
        }

        public async Task<List<string>> UpdateProfileAsync(string userId, string firstName, string lastName, string? phoneNumber)
        {
            firstName = firstName?.Trim() ?? "";
            lastName = lastName?.Trim() ?? "";
            phoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
            var errors = new List<string>();
            if (firstName.Length < 2 || firstName.Length > DataConstants.ApplicationUser.FirstNameMaxLength)
            {
                errors.Add("First name must be between 2 and 50 characters.");
            }
            if (lastName.Length < 2 || lastName.Length > DataConstants.ApplicationUser.LastNameMaxLength)
            {
                errors.Add("Last name must be between 2 and 50 characters.");
            }
            if (phoneNumber != null && (phoneNumber.Length > 30
                || !Regex.IsMatch(phoneNumber, @"^\+?(?:[ -]*[0-9]){7,15}[ -]*$")))
            {
                errors.Add("Phone must contain 7–15 digits with an optional plus, spaces and hyphens.");
            }
            if (errors.Count > 0)
            {
                return errors;
            }
            var user = await users.FindByIdAsync(userId);
            if (user == null || !user.IsActive || user.IsBlockPending)
            {
                errors.Add("Profile is unavailable for editing.");
                return errors;
            }
            user.FirstName = firstName;
            user.LastName = lastName;
            if (user.PhoneNumber != phoneNumber)
            {
                user.PhoneNumber = phoneNumber;
                user.PhoneNumberConfirmed = false;
            }
            try
            {
                var result = await users.UpdateAsync(user);
                if (!result.Succeeded)
                {
                    errors.Add("Changes were not saved. Reload your profile and try again.");
                }
            }
            catch (DbUpdateException)
            {
                errors.Add("Changes were not saved. Reload your profile and try again.");
            }
            return errors;
        }

        public async Task<AccountRegistrationResultDto> RegisterCustomerAsync(string firstName, string lastName, string email, string password)
        {
            firstName = firstName?.Trim() ?? "";
            lastName = lastName?.Trim() ?? "";
            email = email?.Trim() ?? "";
            var errors = new List<string>();
            var validFirstName = firstName.Length >= 2
                && firstName.Length <= DataConstants.ApplicationUser.FirstNameMaxLength;
            var validLastName = lastName.Length >= 2
                && lastName.Length <= DataConstants.ApplicationUser.LastNameMaxLength;
            if (!validFirstName || !validLastName)
            {
                errors.Add("First and last names must be between 2 and 50 characters.");
            }
            if (email.Length == 0 || email.Length > 254 || !new EmailAddressAttribute().IsValid(email))
            {
                errors.Add("Enter a valid email address up to 254 characters.");
            }
            var hasUppercase = false;
            var hasLowercase = false;
            var hasDigit = false;
            if (password != null)
            {
                foreach (var character in password)
                {
                    if (character >= 'A' && character <= 'Z')
                    {
                        hasUppercase = true;
                    }
                    if (character >= 'a' && character <= 'z')
                    {
                        hasLowercase = true;
                    }
                    if (character >= '0' && character <= '9')
                    {
                        hasDigit = true;
                    }
                }
            }
            if (password == null || password.Length < 8 || password.Length > 100
                || !hasUppercase || !hasLowercase || !hasDigit)
            {
                errors.Add("Password must be 8–100 characters and contain an uppercase letter, a lowercase letter and a digit.");
            }
            if (errors.Count != 0)
            {
                return new AccountRegistrationResultDto(null, errors);
            }
            if (!await roles.RoleExistsAsync(RoleNames.Customer))
            {
                return new AccountRegistrationResultDto(null, new[] { "Registration is temporarily unavailable. Please try again later." });
            }

            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync();
                var user = new ApplicationUser
                {
                    FirstName = firstName,
                    LastName = lastName,
                    Email = email,
                    UserName = email,
                    EmailConfirmed = false,
                    IsActive = true,
                    IsBlockPending = false
                };
                var result = await users.CreateAsync(user, password!);
                if (result.Succeeded)
                {
                    result = await users.AddToRoleAsync(user, RoleNames.Customer);
                }
                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();

                    var registrationErrors = new List<string>();
                    foreach (var error in result.Errors)
                    {
                        if (error.Code == "DuplicateEmail" || error.Code == "DuplicateUserName")
                        {
                            registrationErrors.Add("This email address is already registered.");
                        }
                        else
                        {
                            registrationErrors.Add(error.Description);
                        }
                    }
                    return new AccountRegistrationResultDto(null, registrationErrors);
                }
                await transaction.CommitAsync();
                return new AccountRegistrationResultDto(user.Id, Array.Empty<string>());
            }
            catch (DbUpdateException)
            {
                return new AccountRegistrationResultDto(null, new[] { "Registration was not saved. Check your details and try again." });
            }
        }
    }
}
