using Crm.Access.Models;
using Crm.Access.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Crm.Access.Security;

internal static class AccessIdentityServiceCollectionExtensions
{
    /// <summary>
    /// ASP.NET Core Identity's user store for external logins only: no password sign-in, no confirmation flows,
    /// and every password refused (<see cref="NoPasswordsValidator"/>). Claims mappers for each kind of provider.
    /// </summary>
    public static IServiceCollection AddAccessIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AuthOptions>().Bind(configuration.GetSection(AuthOptions.SectionName));
        services.AddIdentityCore<User>(identity =>
            {
                identity.User.RequireUniqueEmail = false;
                identity.SignIn.RequireConfirmedAccount = false;
                identity.SignIn.RequireConfirmedEmail = false;
                identity.Lockout.AllowedForNewUsers = false;
            })
            .AddEntityFrameworkStores<AccessDbContext>()
            .AddPasswordValidator<NoPasswordsValidator>();
        services.AddSingleton<IExternalClaimsMapper, KeycloakClaimsMapper>();
        services.AddSingleton<IExternalClaimsMapper, EntraClaimsMapper>();
        return services;
    }
}
