using Crm.Host.Dtos;
using Crm.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crm.Host.Controllers;

/// <summary>
/// Liveness for monitoring and the SPA shell. The only anonymous API (ADR-011). It reports the release version; the
/// commit only to a signed-in user, so an anonymous caller learns no more than the version (S2A-5).
/// </summary>
[ApiController]
[Route("api/v1/health")]
[Authorize(Policy = HostPolicies.Anonymous)]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status200OK)]
    public HealthResponse Get() =>
        new("ok", BuildInfo.Version, User.Identity?.IsAuthenticated == true ? BuildInfo.Commit : null);
}
