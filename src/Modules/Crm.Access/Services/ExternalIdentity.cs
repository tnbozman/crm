using System.Security.Claims;

namespace Crm.Access.Services;

/// <summary>
/// A validated external sign-in: the provider it came through (scheme name), the token's issuer and subject (the login key,
/// ADR-004), the profile the provider sent, and its claims for role mapping.
/// </summary>
internal sealed record ExternalIdentity(
    string Provider, string Issuer, string Subject, string? DisplayName, string? Email, IReadOnlyList<Claim> Claims);

/// <summary>The outcome of an external sign-in.</summary>
internal abstract record ExternalSignInResult
{
    public const string UnknownIssuer = "unknown_issuer";
    public const string UserDisabled = "user_disabled";
    public const string MissingSubject = "missing_subject";

    private ExternalSignInResult()
    {
    }

    /// <summary>The CRM user to sign in, with the roles mapped from this sign-in's claims.</summary>
    public sealed record SignedIn(Guid UserId, string DisplayName, string SecurityStamp, IReadOnlyList<string> Roles) : ExternalSignInResult;

    /// <summary>Refused, with a reason code from this class (logged as crm.access.sign_in_failed).</summary>
    public sealed record Rejected(string Reason) : ExternalSignInResult;
}
