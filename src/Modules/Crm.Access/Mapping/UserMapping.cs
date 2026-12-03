using Crm.Access.Dtos;
using Crm.Access.Models;

namespace Crm.Access.Mapping;

internal static class UserMapping
{
    public static MeResponse ToMeResponse(this User user, IEnumerable<string> roles, TimeSpan idleTimeout) =>
        new(user.Id, user.DisplayName, user.Email, [.. roles.Order(StringComparer.Ordinal)], (int)idleTimeout.TotalSeconds);
}
