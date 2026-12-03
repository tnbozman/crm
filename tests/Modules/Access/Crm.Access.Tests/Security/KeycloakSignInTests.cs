using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Crm.Access.Dtos;
using Crm.SharedKernel.Modules;
using Crm.SharedKernel.Security;
using Crm.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Security;

/// <summary>
/// The real OIDC flow end to end: the host challenges, the Keycloak realm from .devcontainer signs a persona in, the host
/// redeems the code, validates the ID token and starts a session, and /me shows the persona's CRM roles. Needs Keycloak at
/// CRM_KEYCLOAK_URL (the devcontainer and CI set it); skipped with that reason when it is unset, failed when it is unreachable.
/// </summary>
[Trait("Category", TestCategories.Integration)]
public sealed partial class KeycloakSignInTests(AccessHostDatabase database) : IClassFixture<AccessHostDatabase>
{
    private const string Front = "http://localhost:8080";
    private const string PersonaPassword = "Dev_Only_Persona_Passw0rd!"; // published, development only

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("sales", "Sam Sales", Roles.Sales)]
    [InlineData("auditor", null, Roles.Auditor)]
    public async Task KeycloakPersona_SignsIn_ThroughTheOidcCodeFlow_AndGetsTheirCrmRole(string persona, string? displayName, string role)
    {
        var keycloak = Environment.GetEnvironmentVariable("CRM_KEYCLOAK_URL");
        Assert.SkipWhen(string.IsNullOrWhiteSpace(keycloak), "CRM_KEYCLOAK_URL is not set: start the devcontainer's keycloak service, or run in CI.");
        await using var factory = new KeycloakApiFactory(database.ConnectionString, keycloak!);
        using var app = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost:5001"),
            AllowAutoRedirect = false,
        });
        using var browser = Browser(new Uri(keycloak!));

        using var challenge = await app.GetAsync(new Uri("/api/v1/access/sign-in/keycloak-oidc?returnUrl=/accounts", UriKind.Relative), Cancellation);
        challenge.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var loginPage = await GetFollowingKeycloakRedirectsAsync(browser, challenge.Headers.Location.ShouldNotBeNull());
        var action = WebUtility.HtmlDecode(LoginForm().Match(loginPage).Groups["action"].Value);
        action.ShouldNotBeNullOrEmpty("Keycloak shows its login form");
        using var credentials = new FormUrlEncodedContent(new Dictionary<string, string> { ["username"] = persona, ["password"] = PersonaPassword, ["credentialId"] = "" });
        using var login = await browser.PostAsync(new Uri(action), credentials, Cancellation);
        login.StatusCode.ShouldBe(HttpStatusCode.Found, "Keycloak accepted the persona's password");
        var callback = login.Headers.Location.ShouldNotBeNull();
        callback.GetLeftPart(UriPartial.Path).ShouldBe("https://localhost:5001/signin-oidc/keycloak-oidc");

        using var signedIn = await app.GetAsync(new Uri(callback.PathAndQuery, UriKind.Relative), Cancellation);

        signedIn.StatusCode.ShouldBe(HttpStatusCode.Redirect, await signedIn.Content.ReadAsStringAsync(Cancellation));
        signedIn.Headers.Location.ShouldNotBeNull().OriginalString.ShouldBe("/accounts");
        var me = (await app.GetFromJsonAsync<MeResponse>(new Uri("/api/v1/access/me", UriKind.Relative), Cancellation)).ShouldNotBeNull();
        me.Roles.ShouldBe([role]);
        me.Email.ShouldBe($"{persona}@crm.example");
        if (displayName is not null)
        {
            me.DisplayName.ShouldBe(displayName);
        }
    }

    private static async Task<string> GetFollowingKeycloakRedirectsAsync(HttpClient browser, Uri uri)
    {
        for (var hop = 0; hop < 5; hop++)
        {
            using var response = await browser.GetAsync(uri, Cancellation);
            if (response.StatusCode != HttpStatusCode.Found || response.Headers.Location is not { } next || !next.OriginalString.StartsWith(Front, StringComparison.Ordinal))
            {
                response.StatusCode.ShouldBe(HttpStatusCode.OK, $"{uri} answered {response.StatusCode} {response.Headers.Location}");
                return await response.Content.ReadAsStringAsync(Cancellation);
            }

            uri = next;
        }

        throw new InvalidOperationException($"Keycloak redirected more than five times from {uri}.");
    }

    /// <summary>
    /// The developer's browser: it reaches Keycloak as localhost:8080, which is <paramref name="keycloak"/> from here, and,
    /// like a browser, treats http://localhost as a secure context for Keycloak's Secure cookies (CookieContainer does not).
    /// </summary>
    private static HttpClient Browser(Uri keycloak)
    {
        var sockets = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseProxy = false,
            ConnectCallback = async (context, cancellationToken) =>
            {
                var target = context.DnsEndPoint is { Host: "localhost", Port: 8080 } ? new DnsEndPoint(keycloak.Host, keycloak.Port) : context.DnsEndPoint;
                var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                try
                {
                    await socket.ConnectAsync(target, cancellationToken);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            },
        };
        return new HttpClient(new LocalhostCookieJar { InnerHandler = sockets }, disposeHandler: true);
    }

    private sealed class LocalhostCookieJar : DelegatingHandler
    {
        private readonly Dictionary<string, string> cookies = new(StringComparer.Ordinal);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (cookies.Count > 0)
            {
                request.Headers.Add("Cookie", string.Join("; ", cookies.Select(c => $"{c.Key}={c.Value}")));
            }

            var response = await base.SendAsync(request, cancellationToken);
            foreach (var header in response.Headers.TryGetValues("Set-Cookie", out var values) ? values : [])
            {
                var pair = header.Split(';', 2)[0].Split('=', 2);
                var expired = header.Contains("Max-Age=0", StringComparison.OrdinalIgnoreCase) || pair.Length < 2 || pair[1].Length == 0;
                if (expired)
                {
                    cookies.Remove(pair[0]);
                }
                else
                {
                    cookies[pair[0]] = pair[1];
                }
            }

            return response;
        }
    }

    [GeneratedRegex(@"<form[^>]*\bid=""kc-form-login""[^>]*\baction=""(?<action>[^""]+)""")]
    private static partial Regex LoginForm();

    /// <summary>The host as in Development: keycloak-oidc with the issuer the browser sees and discovery on the back channel.</summary>
    private sealed class KeycloakApiFactory(string connectionString, string keycloak) : TestWebAppFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder
                .UseEnvironment("Development")
                .UseSetting($"ConnectionStrings:{ModuleDatabase.ConnectionStringName}", connectionString)
                .UseSetting("Auth:IdentityProviders:0:Name", "keycloak-oidc")
                .UseSetting("Auth:IdentityProviders:0:Protocol", "Oidc")
                .UseSetting("Auth:IdentityProviders:0:Authority", Front + "/realms/crm")
                .UseSetting("Auth:IdentityProviders:0:MetadataAddress", keycloak.TrimEnd('/') + "/realms/crm/.well-known/openid-configuration")
                .UseSetting("Auth:IdentityProviders:0:ClientId", "crm-web")
                .UseSetting("Auth:IdentityProviders:0:ClientSecret", "crm-web-dev-secret-not-for-production") // published, development only
                .UseSetting("Auth:IdentityProviders:0:ClaimsMapper", "Keycloak");
    }
}
