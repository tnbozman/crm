using Crm.Access.Controllers;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace Crm.Access.Security;

/// <summary>Leaves the dev login controller out of the application when dev login is off, so its route does not exist.</summary>
internal sealed class DevLoginConvention(bool enabled) : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        ArgumentNullException.ThrowIfNull(application);
        if (!enabled)
        {
            application.Controllers.Remove(application.Controllers.Single(c => c.ControllerType == typeof(DevLoginController)));
        }
    }
}
