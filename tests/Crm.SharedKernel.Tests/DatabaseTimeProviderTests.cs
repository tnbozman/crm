using Crm.SharedKernel.Time;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Shouldly;
using Xunit;

namespace Crm.SharedKernel.Tests;

public sealed class DatabaseTimeProviderTests
{
    [Fact]
    public void GetUtcNow_TruncatesToWholeMicroseconds_ThePrecisionPostgreSqlStores()
    {
        var precise = new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.Zero).AddTicks(1_234_567);
        var clock = new DatabaseTimeProvider(new FakeTimeProvider(precise));

        clock.GetUtcNow().ShouldBe(new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.Zero).AddTicks(1_234_560));
    }

    [Fact]
    public void AddCrmClock_BeforeModules_IsTheTimeProviderModulesResolve()
    {
        var services = new ServiceCollection();
        services.AddCrmClock();
        services.TryAddSingleton(TimeProvider.System); // what a module registers as its fallback

        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<TimeProvider>().ShouldBeOfType<DatabaseTimeProvider>();
    }
}
