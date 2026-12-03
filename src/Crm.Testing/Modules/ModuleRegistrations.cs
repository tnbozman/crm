using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Crm.Testing.Modules;

/// <summary>Checks on a module's service registrations (CLAUDE.md, composition and dependency injection).</summary>
public static class ModuleRegistrations
{
    /// <summary>
    /// The module's own classes registered as themselves rather than by an interface, except <paramref name="allowed"/>
    /// (for example the outbox relay, which only its own hosted service resolves).
    /// </summary>
    public static IReadOnlyList<string> ConcreteRegistrations(IServiceCollection services, Assembly module, IReadOnlyCollection<Type> allowed)
    {
        ArgumentNullException.ThrowIfNull(services);
        return [.. services
            .Where(d => d.ServiceType.Assembly == module && d.ServiceType.IsClass && !allowed.Contains(d.ServiceType))
            .Select(d => d.ServiceType.FullName!)
            .Distinct()
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// Builds the container with ValidateOnBuild and ValidateScopes, then resolves, in one scope, every service the module
    /// registers (its service type or implementation is in <paramref name="module"/>). Returns "type: error" for each that
    /// cannot be resolved.
    /// </summary>
    public static IReadOnlyList<string> ResolutionFailures(IServiceCollection services, Assembly module)
    {
        ArgumentNullException.ThrowIfNull(services);
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();
        var failures = new List<string>();
        foreach (var serviceType in services
            .Where(d => !d.ServiceType.IsGenericTypeDefinition
                && (d.ServiceType.Assembly == module || d.ImplementationType?.Assembly == module))
            .Select(d => d.ServiceType)
            .Distinct())
        {
            try
            {
                _ = scope.ServiceProvider.GetServices(serviceType).ToList();
            }
            catch (Exception error) when (error is InvalidOperationException or ArgumentException)
            {
                failures.Add($"{serviceType.FullName}: {error.Message}");
            }
        }

        return failures;
    }
}
