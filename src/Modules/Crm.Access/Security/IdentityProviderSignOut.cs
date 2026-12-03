using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace Crm.Access.Security;

/// <summary>Builds the URL that ends the user's session at the identity provider they signed in through (S1-9c).</summary>
internal static class IdentityProviderSignOut
{
    /// <summary>Where the provider returns the browser, through the handler's signed-out callback.</summary>
    public const string ReturnPath = "/sign-in";

    private static readonly object UrlKey = new();

    /// <summary>
    /// Asks the provider's OIDC handler for its end-session request. Returns null when the provider has no end-session
    /// endpoint. The handler's events put the URL on the request instead of redirecting.
    /// </summary>
    public static async Task<string?> GetUrlAsync(HttpContext context, string provider)
    {
        await context.SignOutAsync(provider, new AuthenticationProperties { RedirectUri = ReturnPath }).ConfigureAwait(false);
        return context.Items.TryGetValue(UrlKey, out var url) ? url as string : null;
    }

    public static void SetUrl(HttpContext context, string url) => context.Items[UrlKey] = url;
}
