namespace Crm.Access.Dtos;

/// <summary>How a visitor may sign in: the allow-listed identity providers, and Development personas when dev login is on.</summary>
internal sealed record SignInOptionsResponse(IReadOnlyList<SignInProviderResponse> Providers, IReadOnlyList<DevPersonaResponse> DevPersonas);

/// <summary>An identity provider on the allow-list: its scheme name (used in the sign-in path) and a label for the sign-in page.</summary>
internal sealed record SignInProviderResponse(string Name, string DisplayName);

/// <summary>A synthetic Development persona (S1-7).</summary>
internal sealed record DevPersonaResponse(string Username, string DisplayName, string Role);
