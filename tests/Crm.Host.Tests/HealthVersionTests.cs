using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Crm.Testing.Builders;
using Shouldly;
using Xunit;

namespace Crm.Host.Tests;

/// <summary>S2A-5: the build stamps the release version and commit; health shows the commit only to a signed-in user.</summary>
public sealed class HealthVersionTests(TestHostFactory factory) : IClassFixture<TestHostFactory>
{
    private static readonly string InformationalVersion =
        typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    private static string ExpectedVersion => InformationalVersion.Split('+')[0];

    [Fact]
    public async Task GetHealth_Anonymous_ReturnsVersionWithoutCommit()
    {
        using var client = factory.CreateClient();

        using var body = await GetHealthAsync(client);

        body.RootElement.GetProperty("version").GetString().ShouldBe(ExpectedVersion);
        body.RootElement.TryGetProperty("commit", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task GetHealth_SignedIn_ReturnsVersionAndCommit()
    {
        using var client = factory.CreateClientFor(new TestUserBuilder().Build());

        using var body = await GetHealthAsync(client);

        body.RootElement.GetProperty("version").GetString().ShouldBe(ExpectedVersion);
        var commit = InformationalVersion.Contains('+', StringComparison.Ordinal) ? InformationalVersion.Split('+')[1] : "unknown";
        body.RootElement.GetProperty("commit").GetString().ShouldBe(commit);
    }

    private static async Task<JsonDocument> GetHealthAsync(HttpClient client)
    {
        using var response = await client.GetAsync(new Uri("/api/v1/health", UriKind.Relative), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken), cancellationToken: TestContext.Current.CancellationToken);
    }
}
