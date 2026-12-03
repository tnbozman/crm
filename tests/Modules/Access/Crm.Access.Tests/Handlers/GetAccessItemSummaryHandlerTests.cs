using Crm.Access.Dtos;
using Crm.Access.Handlers;
using Crm.Access.Persistence.Messaging;
using Crm.Access.Services;
using Crm.Mediator.Contracts.Access;
using Crm.SharedKernel.Security;
using Crm.SharedKernel.Time;
using Crm.Testing;
using Crm.Testing.Outbox;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Handlers;

[Trait("Category", TestCategories.Integration)]
public sealed class GetAccessItemSummaryHandlerTests(AccessDatabase database) : IClassFixture<AccessDatabase>
{
    [Fact]
    public async Task Handle_KnownItem_ReturnsItsSummary()
    {
        await using var db = database.CreateDbContext();
        var items = new ItemService(db, new Outbox(db, new TestMessageContext(), CurrentUser.Anonymous, DatabaseTimeProvider.System), DatabaseTimeProvider.System);
        var created = await items.CreateAsync(new CreateItemRequest("Example"), TestContext.Current.CancellationToken);

        var summary = await new GetAccessItemSummaryHandler(items)
            .Handle(new GetAccessItemSummary(created.Id), TestContext.Current.CancellationToken);

        summary.ShouldBe(new AccessItemSummary(created.Id, "Example"));
    }
}
