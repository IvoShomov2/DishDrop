namespace DishDrop.Core.Services.Accounts
{
    public sealed class AccountRegistrationResult
    {
        public AccountRegistrationResult(string? userId, IReadOnlyList<string> errors)
        {
            UserId = userId;
            Errors = errors;
        }

        public string? UserId { get; }

        public bool Succeeded => UserId != null;

        public IReadOnlyList<string> Errors { get; }
    }
}
