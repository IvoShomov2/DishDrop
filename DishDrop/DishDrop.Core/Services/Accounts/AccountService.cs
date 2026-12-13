using DishDrop.Core.DTOs.Accounts;
using System.ComponentModel.DataAnnotations;
using DishDrop.Data;
using DishDrop.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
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

        public async Task<AccountRegistrationResultDto> RegisterCustomerAsync(string firstName, string lastName, string email, string password)
        {
            firstName = firstName?.Trim() ?? "";
            lastName = lastName?.Trim() ?? "";
            email = email?.Trim() ?? "";
            var errors = new List<string>();
            if (firstName.Length < 2 || firstName.Length > 50 || lastName.Length < 2 || lastName.Length > 50)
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
                    db.ChangeTracker.Clear();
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
            catch (DbUpdateException exception) when (IsDuplicateEmail(exception))
            {
                // The transaction has been disposed before entering this catch.
                db.ChangeTracker.Clear();
                return new AccountRegistrationResultDto(null, new[] { "Този имейл адрес вече е регистриран." });
            }
            catch (Exception exception) when (IsDeadlock(exception))
            {
                // SQL Server rolls back the victim transaction; disposal above also
                // ensures no uncommitted account/membership can survive this response.
                db.ChangeTracker.Clear();
                return new AccountRegistrationResultDto(null, new[] { "Възникна едновременна регистрация. Опитайте отново." });
            }
        }

        private static bool IsDeadlock(Exception exception)
        {
            for (Exception? error = exception; error != null; error = error.InnerException)
            {
                if (error is SqlException sql && sql.Number == 1205)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsDuplicateEmail(DbUpdateException exception)
        {
            if (exception.InnerException is not SqlException sql)
            {
                return false;
            }

            foreach (SqlError error in sql.Errors)
            {
                if (error.Number != 2601 && error.Number != 2627)
                {
                    continue;
                }
                if (error.Message.Contains("EmailIndex", StringComparison.Ordinal)
                    || error.Message.Contains("UserNameIndex", StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
