namespace Crm.Testing.Auth;

/// <summary>A synthetic signed-in user for API tests. Build with <see cref="Builders.TestUserBuilder"/>.</summary>
public sealed record TestUser(
    Guid Id,
    string Name,
    string Email,
    IReadOnlyList<string> Roles,
    IReadOnlyList<Guid> TeamIds,
    IReadOnlyList<Guid> BusinessUnitIds)
{
    /// <summary>Other session claims, such as the identity provider the session came from.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> OtherClaims { get; init; } = [];
}
