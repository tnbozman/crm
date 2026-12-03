using Crm.Access.Models;
using Microsoft.AspNetCore.Identity;

namespace Crm.Access.Security;

/// <summary>The CRM holds no passwords (ADR-004): Identity refuses every attempt to set one.</summary>
internal sealed class NoPasswordsValidator : IPasswordValidator<User>
{
    public const string Code = "PasswordsNotAccepted";

    public Task<IdentityResult> ValidateAsync(UserManager<User> manager, User user, string? password) =>
        Task.FromResult(IdentityResult.Failed(new IdentityError
        {
            Code = Code,
            Description = "The CRM does not store passwords; users sign in through an identity provider.",
        }));
}
