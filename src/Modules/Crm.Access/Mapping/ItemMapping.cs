using Crm.Access.Dtos;
using Crm.Access.Models;

namespace Crm.Access.Mapping;

internal static class ItemMapping
{
    public static ItemResponse ToResponse(this Item item) => new(item.Id, item.Name, item.CreatedAt);
}
