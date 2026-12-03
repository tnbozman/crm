using Crm.SharedKernel.Modules;
using Crm.Testing;
using Microsoft.AspNetCore.Hosting;

namespace Crm.Access.Tests;

/// <summary>The real host, with the Access module's connection string pointing at a test database.</summary>
public sealed class AccessApiFactory(string connectionString) : TestWebAppFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting($"ConnectionStrings:{ModuleDatabase.ConnectionStringName}", connectionString);
}
