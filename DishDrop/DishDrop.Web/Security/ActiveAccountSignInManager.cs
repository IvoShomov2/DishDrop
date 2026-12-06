using DishDrop.Data.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace DishDrop.Web.Security
{
    public sealed class ActiveAccountSignInManager : SignInManager<ApplicationUser>
    {
        public ActiveAccountSignInManager(UserManager<ApplicationUser> users, IHttpContextAccessor context,
            IUserClaimsPrincipalFactory<ApplicationUser> claims, IOptions<IdentityOptions> options,
            ILogger<SignInManager<ApplicationUser>> logger, IAuthenticationSchemeProvider schemes,
            IUserConfirmation<ApplicationUser> confirmation)
            : base(users, context, claims, options, logger, schemes, confirmation)
        {
        }

        public override async Task<bool> CanSignInAsync(ApplicationUser user)
        {
            return user.IsActive && await base.CanSignInAsync(user);
        }
    }
}
