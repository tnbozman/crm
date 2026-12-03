using Crm.Access.Dtos;

namespace Crm.Access.Services;

internal interface IItemService
{
    /// <summary>The item, or <see cref="Crm.SharedKernel.Errors.NotFoundException"/>.</summary>
    Task<ItemResponse> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<ItemResponse> CreateAsync(CreateItemRequest request, CancellationToken cancellationToken);
}
