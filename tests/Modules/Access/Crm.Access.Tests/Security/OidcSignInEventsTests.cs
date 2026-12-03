using System.Security.Claims;
using Crm.Access.Security;
using Crm.Access.Services;
using Crm.SharedKernel.Security;
using Crm.Testing;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Security;

[Trait("Category", TestCategories.Integration)]
public sealed class OidcSignInEventsTests(AccessDatabase database) : IClassFixture<AccessDatabase>
{
    private const string KeycloakIssuer = "http://localhost:8080/realms/crm";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task TokenValidated_ReplacesTheTokenPrincipal_WithTheCrmUser()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);
        var context = TokenValidated(access, Token("subject-1", "Sam Sales", "sales@crm.example", "Sales"));

        await access.Get<OidcSignInEvents>().TokenValidated(context);

        context.Result.ShouldBeNull("the sign-in goes ahead");
        var principal = context.Principal.ShouldNotBeNull();
        principal.Identity.ShouldNotBeNull().IsAuthenticated.ShouldBeTrue();
        var user = CurrentUser.FromPrincipal(principal);
        user.Roles.ShouldBe([Roles.Sales]);
        principal.FindFirstValue(ClaimTypes.Name).ShouldBe("Sam Sales");
        principal.FindFirstValue(AccessAuthentication.IdentityProviderClaim).ShouldBe("keycloak-oidc");
        principal.FindFirstValue(new IdentityOptions().ClaimsIdentity.SecurityStampClaimType).ShouldNotBeNullOrEmpty();
        principal.FindFirst("sub").ShouldBeNull("the session carries the CRM user, not the token's claims");
        principal.FindFirst("email").ShouldBeNull("the session cookie carries no email address");
    }

    [Fact]
    public async Task TokenValidated_ForADisabledUser_FailsTheSignIn()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);
        var signedIn = (ExternalSignInResult.SignedIn)await access.SignInAsync(
            new ExternalIdentity("keycloak-oidc", KeycloakIssuer, "subject-2", "Dee", null, []), Cancellation);
        await using (var db = database.CreateDbContext())
        {
            (await db.Users.FindAsync([signedIn.UserId], Cancellation)).ShouldNotBeNull().Disable();
            await db.SaveChangesAsync(Cancellation);
        }

        var context = TokenValidated(access, Token("subject-2", "Dee", null));

        await access.Get<OidcSignInEvents>().TokenValidated(context);

        context.Result.ShouldNotBeNull().Failure.ShouldNotBeNull().Message.ShouldBe(ExternalSignInResult.UserDisabled);
    }

    [Fact]
    public async Task RemoteFailure_FromTheProtocol_IsLoggedAsAFailedSignIn_WithoutTheMessage()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);
        var context = new RemoteFailureContext(new DefaultHttpContext(), Scheme(),
            access.Get<IOptionsMonitor<OpenIdConnectOptions>>().Get("keycloak-oidc"), new AuthenticationFailureException("IDX10214: secret detail"));

        await access.Get<OidcSignInEvents>().RemoteFailure(context);

        var entry = access.Logs.Single(e => e.EventId.Name == "crm.access.sign_in_failed");
        entry.Line.ShouldContain("protocol_error");
        entry.Line.ShouldNotContain("secret detail");
    }

    [Theory]
    [InlineData(ExternalSignInResult.UserDisabled, "/?signInError=user_disabled")]
    [InlineData("IDX10214: Audience validation failed. Audiences: 'someone-else'", "/?signInError=sign_in_failed")]
    public async Task RemoteFailure_RedirectsToTheApp_WithAReasonCodeOnly(string failure, string expectedLocation)
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);
        var http = new DefaultHttpContext();
        var context = new RemoteFailureContext(http, Scheme(), access.Get<IOptionsMonitor<OpenIdConnectOptions>>().Get("keycloak-oidc"),
            new AuthenticationFailureException(failure));

        await access.Get<OidcSignInEvents>().RemoteFailure(context);

        context.Result.ShouldNotBeNull().Handled.ShouldBeTrue();
        http.Response.StatusCode.ShouldBe(StatusCodes.Status302Found);
        http.Response.Headers.Location.ToString().ShouldBe(expectedLocation);
    }

    private static TokenValidatedContext TokenValidated(AccessServices access, ClaimsPrincipal token) =>
        new(new DefaultHttpContext { RequestServices = access.Services }, Scheme(), access.Get<IOptionsMonitor<OpenIdConnectOptions>>().Get("keycloak-oidc"), token, new AuthenticationProperties());

    private static AuthenticationScheme Scheme() => new("keycloak-oidc", null, typeof(OpenIdConnectHandler));

    /// <summary>An ID token's principal as the handler builds it with MapInboundClaims off: protocol claim names, issued by the IdP.</summary>
    private static ClaimsPrincipal Token(string subject, string name, string? email, params string[] roles)
    {
        List<Claim> claims =
        [
            new("sub", subject, ClaimValueTypes.String, KeycloakIssuer),
            new("name", name, ClaimValueTypes.String, KeycloakIssuer),
            .. roles.Select(r => new Claim("roles", r, ClaimValueTypes.String, KeycloakIssuer)),
        ];
        if (email is not null)
        {
            claims.Add(new Claim("email", email, ClaimValueTypes.String, KeycloakIssuer));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "AuthenticationTypes.Federation", "name", "roles"));
    }
}
