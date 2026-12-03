using Crm.Access.Persistence.Messaging;
using Crm.Mediator.Contracts.Access;
using Crm.SharedKernel.Security;
using Crm.Testing;
using Crm.Testing.Outbox;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Persistence;

[Trait("Category", TestCategories.Integration)]
public sealed class AccessOutboxRelayServiceTests(AccessHostDatabase database) : IClassFixture<AccessHostDatabase>, IDisposable
{
    private readonly AccessApiFactory factory = new(database.ConnectionString);

    [Fact]
    public async Task Host_RunsTheRelay_SoAnOutboxMessageIsPublished()
    {
        _ = factory.Server; // starts the host and its hosted relay
        Guid messageId;
        await using (var db = database.CreateDbContext())
        {
            messageId = new Outbox(db, new TestMessageContext(), CurrentUser.Anonymous, TimeProvider.System)
                .Enqueue(new AccessUserCreated(Guid.CreateVersion7(), "relay-test"));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
        DateTimeOffset? processedAt = null;
        while (processedAt is null && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(200), TestContext.Current.CancellationToken);
            await using var db = database.CreateDbContext();
            processedAt = await db.OutboxMessages
                .Where(m => m.MessageId == messageId)
                .Select(m => m.ProcessedAt)
                .SingleOrDefaultAsync(TestContext.Current.CancellationToken);
        }

        processedAt.ShouldNotBeNull("the module registers a hosted relay that publishes its outbox");
    }

    public void Dispose() => factory.Dispose();
}
