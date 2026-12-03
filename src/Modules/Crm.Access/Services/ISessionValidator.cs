namespace Crm.Access.Services;

/// <summary>
/// Checks on every request that a cookie session still belongs to an enabled user with the same security stamp (S1-10).
/// Disabling a user changes the stamp, so their live sessions end on their next request.
/// </summary>
/// <remarks>
/// Runs during authentication, before the request's user is known, so it must not depend on ICurrentUser: resolving that
/// here would fix the request's current user as anonymous.
/// </remarks>
internal interface ISessionValidator
{
    Task<bool> IsCurrentAsync(Guid userId, string securityStamp, CancellationToken cancellationToken);
}
