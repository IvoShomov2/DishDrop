namespace DishDrop.Core.DTOs.Accounts
{
    public class AccountRegistrationResultDto
    {
        public AccountRegistrationResultDto(string? userId, IReadOnlyList<string> errors)
        {
            UserId = userId;
            Errors = errors;
        }

        public string? UserId { get; }

        public bool Succeeded => UserId != null;

        public IReadOnlyList<string> Errors { get; }
    }
}
