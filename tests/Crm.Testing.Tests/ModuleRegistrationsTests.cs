using Crm.Testing.Modules;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Crm.Testing.Tests;

public sealed class ModuleRegistrationsTests
{
    [Fact]
    public void ConcreteRegistrations_ListsModuleClassesRegisteredAsThemselves()
    {
        var services = new ServiceCollection()
            .AddScoped<IGreeter, Greeter>()
            .AddScoped<Greeter>()
            .AddScoped<Relay>()
            .AddScoped<List<string>>();

        ModuleRegistrations.ConcreteRegistrations(services, typeof(Greeter).Assembly, allowed: [typeof(Relay)])
            .ShouldBe([typeof(Greeter).FullName!], "the module's own class registered without its interface; framework types are not the module's");
    }

    [Fact]
    public void ResolutionFailures_ResolvesEachModuleServiceInAScope_AndReportsTheOnesThatThrow()
    {
        var services = new ServiceCollection()
            .AddScoped<IGreeter, Greeter>()
            .AddScoped<IBroken>(_ => throw new InvalidOperationException("missing configuration"))
            .AddScoped<Relay>();

        ModuleRegistrations.ResolutionFailures(services, typeof(Greeter).Assembly)
            .ShouldBe([$"{typeof(IBroken).FullName}: missing configuration"]);
    }

    internal interface IGreeter;

    internal interface IBroken;

    internal sealed class Greeter : IGreeter;

    internal sealed class Relay;
}
