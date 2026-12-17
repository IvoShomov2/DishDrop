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
                errors.Add("Името трябва да е между 2 и 50 знака.");
            }
            if (lastName.Length < 2 || lastName.Length > DataConstants.ApplicationUser.LastNameMaxLength)
            {
                errors.Add("Фамилията трябва да е между 2 и 50 знака.");
            }
            if (phoneNumber != null && (phoneNumber.Length > 30
                || !Regex.IsMatch(phoneNumber, @"^\+?(?:[ -]*[0-9]){7,15}[ -]*$")))
            {
                errors.Add("Телефонът трябва да съдържа 7–15 цифри, с незадължителен плюс, интервали и тирета.");
            }
            if (errors.Count > 0)
            {
                return errors;
            }
            var user = await users.FindByIdAsync(userId);
            if (user == null || !user.IsActive || user.IsBlockPending)
            {
                errors.Add("Профилът не е достъпен за промени.");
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
                    errors.Add("Промените не са запазени. Презаредете профила и опитайте отново.");
                }
            }
            catch (DbUpdateException)
            {
                errors.Add("Промените не са запазени. Презаредете профила и опитайте отново.");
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
                errors.Add("Името и фамилията трябва да са между 2 и 50 знака.");
            }
            if (email.Length == 0 || email.Length > 254 || !new EmailAddressAttribute().IsValid(email))
            {
                errors.Add("Въведете валиден имейл адрес до 254 знака.");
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
                errors.Add("Паролата трябва да е между 8 и 100 знака и да съдържа главна буква, малка буква и цифра.");
            }
            if (errors.Count != 0)
            {
                return new AccountRegistrationResultDto(null, errors);
            }
            if (!await roles.RoleExistsAsync(RoleNames.Customer))
            {
                return new AccountRegistrationResultDto(null, new[] { "Регистрацията временно не е достъпна. Моля, опитайте по-късно." });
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
                            registrationErrors.Add("Този имейл адрес вече е регистриран.");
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
                return new AccountRegistrationResultDto(null, new[] { "Регистрацията не е запазена. Проверете данните и опитайте отново." });
            }
        }
    }
}
