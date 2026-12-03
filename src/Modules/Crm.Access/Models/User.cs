using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Identity;

namespace Crm.Access.Models;

/// <summary>
/// A CRM user. Created at the first external sign-in and keyed by its external logins (issuer + subject, ADR-004).
/// The base class's password, phone and two-factor columns are never used: the CRM holds no credentials.
/// </summary>
internal sealed class User : IdentityUser<Guid>
{
    public User(Guid id, string displayName, string? email, DateTimeOffset createdAt)
    {
        Id = id;
        UserName = id.ToString("N");
        SecurityStamp = Guid.CreateVersion7().ToString("N");
        CreatedAt = createdAt;
        RecordSignIn(displayName, email, createdAt);
    }

    /// <summary>For EF Core.</summary>
    private User()
    {
        DisplayName = string.Empty;
    }

    public const int DisplayNameMaxLength = 200;

    public string DisplayName { get; private set; }

    public bool IsDisabled { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset LastSignInAt { get; private set; }

    /// <summary>Refreshes the profile the identity provider sent, which is the source of truth for it.</summary>
    [MemberNotNull(nameof(DisplayName))]
    public void RecordSignIn(string displayName, string? email, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        DisplayName = displayName.Trim()[..Math.Min(displayName.Trim().Length, DisplayNameMaxLength)];
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        LastSignInAt = at;
    }

    /// <summary>
    /// Stops the user signing in. A new security stamp ends their live sessions (S1-10b), and a new concurrency stamp
    /// refuses a change based on what was read before this one.
    /// </summary>
    public void Disable()
    {
        IsDisabled = true;
        SecurityStamp = Guid.CreateVersion7().ToString("N");
        ConcurrencyStamp = Guid.CreateVersion7().ToString("N");
    }

    public void Enable()
    {
        IsDisabled = false;
        ConcurrencyStamp = Guid.CreateVersion7().ToString("N");
    }
}
