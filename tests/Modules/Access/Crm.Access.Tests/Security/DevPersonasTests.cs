using System.Text.Json;
using Crm.Access.Security;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Security;

public sealed class DevPersonasTests
{
    [Fact]
    public void DevPersonas_MatchTheKeycloakRealmPersonas()
    {
        using var realm = JsonDocument.Parse(File.ReadAllText(RealmFile()));
        var keycloak = realm.RootElement.GetProperty("users").EnumerateArray()
            .Select(u => (
                Username: u.GetProperty("username").GetString()!,
                DisplayName: $"{u.GetProperty("firstName").GetString()} {u.GetProperty("lastName").GetString()}",
                Email: u.GetProperty("email").GetString()!,
                Role: u.GetProperty("realmRoles").EnumerateArray().Single().GetString()!))
            .OrderBy(p => p.Username, StringComparer.Ordinal)
            .ToList();

        DevPersonas.All.Select(p => (p.Username, p.DisplayName, p.Email, p.Role)).OrderBy(p => p.Username, StringComparer.Ordinal)
            .ToList().ShouldBe(keycloak, "dev login and Keycloak sign in the same people with the same roles");
    }

    private static string RealmFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Crm.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new InvalidOperationException("Crm.slnx not found"), ".devcontainer", "keycloak", "crm-realm.json");
    }
}
