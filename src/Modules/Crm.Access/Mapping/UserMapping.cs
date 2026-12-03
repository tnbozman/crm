using Crm.Access.Dtos;
using Crm.Access.Models;

namespace Crm.Access.Mapping;

internal static class UserMapping
{
    public static UserSummaryResponse ToSummary(this User user) =>
        new(user.Id, user.DisplayName, user.Email, user.IsDisabled, user.LastSignInAt, user.ConcurrencyStamp ?? string.Empty);

    public static MeResponse ToMeResponse(this User user, IEnumerable<string> roles, TimeSpan idleTimeout) =>
        new(user.Id, user.DisplayName, user.Email, [.. roles.Order(StringComparer.Ordinal)], (int)idleTimeout.TotalSeconds);
}
