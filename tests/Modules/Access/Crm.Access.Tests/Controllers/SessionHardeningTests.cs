using System.Net;
using System.Net.Http.Json;
using Crm.Access.Dtos;
using Microsoft.EntityFrameworkCore;
using Crm.Testing;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Controllers;

/// <summary>S1-8: the session cookie's flags, and antiforgery on state-changing calls made with the session cookie.</summary>
[Trait("Category", TestCategories.Integration)]
public sealed class SessionHardeningTests(AccessHostDatabase database) : IClassFixture<AccessHostDatabase>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static WebApplicationFactoryClientOptions Https => new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false };

    [Fact]
    public async Task Cookies_AreSecureHttpOnlySameSiteStrict()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: true);
        using var client = factory.CreateClient(Https);

        using var signIn = await client.PostAsync(new Uri("/api/v1/access/dev-sign-in/sales", UriKind.Relative), null, Cancellation);

        var session = signIn.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("__Host-crm-session=", StringComparison.Ordinal)).ToLowerInvariant();
        session.ShouldContain("; secure");
        session.ShouldContain("; httponly");
        session.ShouldContain("; samesite=strict");
        session.ShouldContain("; path=/");
        session.ShouldNotContain("domain=");
    }

    [Fact]
    public async Task StateChangingRequest_WithoutAntiforgeryToken_Returns400or403()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: true);
        using var client = factory.CreateClient(Https);
        (await client.PostAsync(new Uri("/api/v1/access/dev-sign-in/sales", UriKind.Relative), null, Cancellation)).Dispose();

        using var response = await client.PostAsync(new Uri("/api/v1/access/sign-out", UriKind.Relative), null, Cancellation);

        response.StatusCode.ShouldBeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task StateChangingRequest_WithTheAntiforgeryToken_Succeeds()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: true);
        using var client = factory.CreateClient(Https);
        (await client.PostAsync(new Uri("/api/v1/access/dev-sign-in/sales", UriKind.Relative), null, Cancellation)).Dispose();
        using var me = await client.GetAsync(new Uri("/api/v1/access/me", UriKind.Relative), Cancellation);
        var xsrf = me.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("__Host-XSRF-TOKEN=", StringComparison.Ordinal));
        xsrf.ToLowerInvariant().ShouldNotContain("httponly", customMessage: "the SPA reads it to echo it in a header");
        xsrf.ToLowerInvariant().ShouldContain("samesite=strict");
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/api/v1/access/sign-out", UriKind.Relative));
        request.Headers.Add("X-XSRF-TOKEN", Uri.UnescapeDataString(xsrf.Split(';')[0]["__Host-XSRF-TOKEN=".Length..]));

        using var response = await client.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DisabledUser_ExistingSession_IsRejectedOnTheNextRequest()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: true);
        using var client = factory.CreateClient(Https);
        (await client.PostAsync(new Uri("/api/v1/access/dev-sign-in/delivery", UriKind.Relative), null, Cancellation)).Dispose();
        var me = (await client.GetFromJsonAsync<MeResponse>(new Uri("/api/v1/access/me", UriKind.Relative), Cancellation)).ShouldNotBeNull();

        await using (var db = database.CreateDbContext())
        {
            var user = await db.Users.SingleAsync(u => u.Id == me.Id, Cancellation);
            user.Disable();
            await db.SaveChangesAsync(Cancellation);
        }

        using var response = await client.GetAsync(new Uri("/api/v1/access/me", UriKind.Relative), Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, "the session's security stamp no longer matches");

        await using (var db = database.CreateDbContext())
        {
            var user = await db.Users.SingleAsync(u => u.Id == me.Id, Cancellation);
            user.Enable();
            await db.SaveChangesAsync(Cancellation);
        }
    }

    [Fact]
    public async Task SessionOfAUserWhoseStampChanged_IsRejected_EvenOnceEnabledAgain()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: true);
        using var client = factory.CreateClient(Https);
        (await client.PostAsync(new Uri("/api/v1/access/dev-sign-in/finance", UriKind.Relative), null, Cancellation)).Dispose();
        var me = (await client.GetFromJsonAsync<MeResponse>(new Uri("/api/v1/access/me", UriKind.Relative), Cancellation)).ShouldNotBeNull();

        await using (var db = database.CreateDbContext())
        {
            var user = await db.Users.SingleAsync(u => u.Id == me.Id, Cancellation);
            user.Disable();
            user.Enable();
            await db.SaveChangesAsync(Cancellation);
        }

        using var response = await client.GetAsync(new Uri("/api/v1/access/me", UriKind.Relative), Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, "enabling a user again does not revive sessions from before the disable");
    }
}
