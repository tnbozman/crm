using System.Net;
using System.Net.Http.Json;
using Crm.Access.Dtos;
using Crm.Testing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Time.Testing;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Controllers;

/// <summary>S1-9b: the session ends after a period with no requests (idle timeout), renewed by every request.</summary>
[Trait("Category", TestCategories.Integration)]
public sealed class SessionExpiryTests(AccessHostDatabase database) : IClassFixture<AccessHostDatabase>
{
    private static readonly Uri Me = new("/api/v1/access/me", UriKind.Relative);

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 3, 9, 0, 0, TimeSpan.Zero));

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static WebApplicationFactoryClientOptions Https => new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false };

    private static async Task<HttpClient> SignedInClient(AccessApiFactory factory)
    {
        var client = factory.CreateClient(Https);
        (await client.PostAsync(new Uri("/api/v1/access/dev-sign-in/sales", UriKind.Relative), null, Cancellation)).Dispose();
        return client;
    }

    [Fact]
    public async Task Session_IdleLongerThanTheTimeout_IsRejected()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: true, clock);
        using var client = await SignedInClient(factory);

        clock.Advance(TimeSpan.FromMinutes(16));
        using var response = await client.GetAsync(Me, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, "the default idle timeout is 15 minutes");
    }

    [Fact]
    public async Task Session_IsRenewedByEveryRequest()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: true, clock);
        using var client = await SignedInClient(factory);

        clock.Advance(TimeSpan.FromMinutes(5));
        (await client.GetAsync(Me, Cancellation)).Dispose();
        clock.Advance(TimeSpan.FromMinutes(14));
        using var response = await client.GetAsync(Me, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, "19 minutes after sign-in, but only 14 since the last request");
    }

    [Fact]
    public async Task Session_IdleTimeout_IsConfigurable()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: true, clock, idleTimeout: "00:05:00");
        using var client = await SignedInClient(factory);

        clock.Advance(TimeSpan.FromMinutes(6));
        using var response = await client.GetAsync(Me, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_ReportsTheIdleTimeout_SoTheSpaCanWarnBeforeIt()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: true, clock, idleTimeout: "00:10:00");
        using var client = await SignedInClient(factory);

        var me = await client.GetFromJsonAsync<MeResponse>(Me, Cancellation);

        me.ShouldNotBeNull().IdleTimeoutSeconds.ShouldBe(600);
    }
}
