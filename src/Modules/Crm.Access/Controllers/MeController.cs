using Crm.Access.Dtos;
using Crm.Access.Services;
using Crm.SharedKernel.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Crm.Access.Controllers;

/// <summary>The signed-in user's own account.</summary>
[ApiController]
[Route("api/v1/access/me")]
[Authorize(Policy = Policies.SignedIn)]
internal sealed class MeController(IAccountService accounts) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<MeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<MeResponse> Get(CancellationToken cancellationToken) => accounts.GetCurrentAsync(cancellationToken);
}
