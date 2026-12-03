using Crm.Host;
using Crm.Host.Security;
using Crm.SharedKernel.Errors;
using Crm.Mediator;
using Crm.SharedKernel.Modules;
using Crm.SharedKernel.Security;
using Crm.SharedKernel.Time;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddCrmErrorHandling();
builder.Services.AddOpenApi();
var modules = new ModuleRegistry(HostModules.All);
builder.Services.AddCrmClock(); // before the modules, whose TryAdd fallback it replaces
builder.Services.AddModules(modules, builder.Configuration);
builder.Services.AddMediator(modules);

builder.Services
    .AddAuthentication(NoSignInAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, NoSignInAuthenticationHandler>(NoSignInAuthenticationHandler.SchemeName, configureOptions: null);

builder.Services.AddCurrentUser();
builder.Services.AddCrmAuthorization()
    .AddPolicy(HostPolicies.Anonymous, policy => policy.RequireAssertion(_ => true));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// The built SPA (wwwroot) is public: static files are served before authentication.
// UseStaticFiles reads wwwroot from disk, which works for files the frontend build creates (docs/environment.md §4).
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Unknown /api routes never fall through to the SPA: 404 problem details for signed-in callers,
// 401 for anonymous ones through the fallback policy (ADR-011).
app.MapFallback("/api/{**path}", () => Results.Problem(statusCode: StatusCodes.Status404NotFound));

// History-mode client routes get the SPA shell. The shell holds no data, so it is open (ADR-011).
app.MapFallbackToFile("index.html").RequireAuthorization(HostPolicies.Anonymous);

app.Run();
