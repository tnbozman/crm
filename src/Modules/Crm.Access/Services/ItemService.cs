using Crm.Access.Dtos;
using Crm.Access.Mapping;
using Crm.Access.Models;
using Crm.Access.Persistence;
using Crm.Access.Persistence.Messaging;
using Crm.Mediator.Contracts.Access;
using Crm.SharedKernel.Errors;
using Microsoft.EntityFrameworkCore;

namespace Crm.Access.Services;

internal sealed class ItemService(AccessDbContext db, IOutbox outbox, TimeProvider clock) : IItemService
{
    public async Task<ItemResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.Items.AsNoTracking().SingleOrDefaultAsync(i => i.Id == id, cancellationToken).ConfigureAwait(false);
        return item?.ToResponse() ?? throw new NotFoundException($"Item {id} was not found.");
    }

    public async Task<ItemResponse> CreateAsync(CreateItemRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = new Item(Guid.CreateVersion7(), request.Name, clock.GetUtcNow());
        db.Items.Add(item);
        outbox.Enqueue(new AccessItemCreated(item.Id, item.Name)); // saved in the same transaction as the item
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return item.ToResponse();
    }
}
