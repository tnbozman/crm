using System.Reflection;
using Crm.Access.Persistence;
using Crm.Access.Persistence.Messaging;
using Crm.Access.Security;
using Crm.Access.Services;
using Crm.Mediator;
using Crm.SharedKernel.Modules;
using Crm.SharedKernel.Time;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crm.Access;

/// <summary>The Access module's registration with the host (the only public type in the module, ADR-012).</summary>
public sealed class AccessModule : IModule
{
    public string Name => "Access";

    public Assembly ControllersAssembly => typeof(AccessModule).Assembly;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<TimeProvider>(DatabaseTimeProvider.System);
        services.AddAccessDbContext(configuration);
        services.AddScoped<IOutbox, Outbox>();
        services.AddScoped<IInbox, Inbox>();
        services.AddSingleton<OutboxMetrics>();
        services.AddScoped<AccessOutboxRelay>();
        services.AddHostedService<AccessOutboxRelayService>();
        services.AddAccessIdentity(configuration);
        services.AddAccessAuthentication(configuration);
        services.AddScoped<IExternalSignInService, ExternalSignInService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IUserAdministrationService, UserAdministrationService>();
        services.AddScoped<ISessionValidator, SessionValidator>();
        services.AddScoped<IDevLoginService, DevLoginService>();
    }
}
