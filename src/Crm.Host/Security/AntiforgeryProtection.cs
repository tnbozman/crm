using Crm.SharedKernel.Errors;
using Crm.SharedKernel.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;

namespace Crm.Host.Security;

/// <summary>
/// Antiforgery for the SPA (S1-8, architecture §6): every safe /api response refreshes a readable <c>__Host-XSRF-TOKEN</c>
/// cookie, and a state-changing request authenticated by the session cookie must echo it in <c>X-XSRF-TOKEN</c>.
/// Requests not authenticated by the session cookie (anonymous sign-in starts, test schemes) carry no ambient credential.
/// </summary>
internal static class AntiforgeryProtection
{
    public const string HeaderName = "X-XSRF-TOKEN";
    public const string RequestTokenCookie = "__Host-XSRF-TOKEN";

    public static IServiceCollection AddCrmAntiforgery(this IServiceCollection services) =>
        services.AddAntiforgery(options =>
        {
            options.HeaderName = HeaderName;
            options.Cookie.Name = "__Host-crm-antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Path = "/";
        });

    /// <summary>Runs after authentication, before authorisation.</summary>
    public static IApplicationBuilder UseCrmAntiforgery(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
            if (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
            {
                // Secure cookies only over HTTPS; the session cookie is never sent over HTTP either.
                if (context.Request.IsHttps && context.Request.Path.StartsWithSegments("/api", StringComparison.Ordinal))
                {
                    var tokens = antiforgery.GetAndStoreTokens(context);
                    context.Response.Cookies.Append(RequestTokenCookie, tokens.RequestToken!, new CookieOptions
                    {
                        HttpOnly = false, // the SPA reads it and echoes it in X-XSRF-TOKEN
                        Secure = true,
                        SameSite = SameSiteMode.Strict,
                        Path = "/",
                    });
                }
            }
            else if (IsSessionAuthenticated(context) && !await antiforgery.IsRequestValidAsync(context).ConfigureAwait(false))
            {
                throw new RequestValidationException(new Dictionary<string, string[]>
                {
                    [HeaderName] = ["A state-changing request needs the antiforgery token from the __Host-XSRF-TOKEN cookie."],
                });
            }

            await next(context).ConfigureAwait(false);
        });

    private static bool IsSessionAuthenticated(HttpContext context) =>
        context.Features.Get<IAuthenticateResultFeature>()?.AuthenticateResult?.Ticket?.AuthenticationScheme == CrmAuthentication.SessionScheme;
}
