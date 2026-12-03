using Crm.Access.Services;
using Crm.Mediator;
using Crm.Mediator.Contracts.Access;

namespace Crm.Access.Handlers;

/// <summary>Answers other modules' <see cref="GetAccessItemSummary"/>. Thin: delegates to the service (ADR-009).</summary>
internal sealed class GetAccessItemSummaryHandler(IItemService items) : IRequestHandler<GetAccessItemSummary, AccessItemSummary>
{
    public async Task<AccessItemSummary> Handle(GetAccessItemSummary request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var item = await items.GetAsync(request.ItemId, cancellationToken).ConfigureAwait(false);
        return new AccessItemSummary(item.Id, item.Name);
    }
}
