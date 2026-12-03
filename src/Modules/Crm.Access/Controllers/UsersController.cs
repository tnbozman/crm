using Crm.Access.Dtos;
using Crm.Access.Services;
using Crm.SharedKernel.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Crm.Access.Controllers;

/// <summary>User administration (S1-10). Admins only. Users are created at sign-in, and by SCIM from S2B.</summary>
[ApiController]
[Route("api/v1/access/users")]
[Authorize(Policy = Policies.Admin)]
internal sealed class UsersController(IUserAdministrationService users) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UserSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IReadOnlyList<UserSummaryResponse>> List(CancellationToken cancellationToken) => users.ListAsync(cancellationToken);

    /// <summary>Stops the user signing in and ends their live sessions.</summary>
    [HttpPost("{id:guid}/disable")]
    [ProducesResponseType<UserSummaryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<UserSummaryResponse> Disable(Guid id, ChangeUserStatusRequest request, CancellationToken cancellationToken) =>
        users.DisableAsync(id, request.Version, cancellationToken);

    [HttpPost("{id:guid}/enable")]
    [ProducesResponseType<UserSummaryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<UserSummaryResponse> Enable(Guid id, ChangeUserStatusRequest request, CancellationToken cancellationToken) =>
        users.EnableAsync(id, request.Version, cancellationToken);
}
