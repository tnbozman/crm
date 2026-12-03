using System.Diagnostics.Metrics;
using Crm.Host.Persistence;
using Crm.Access.Models;
using Crm.Access.Persistence;
using Crm.Access.Persistence.Messaging;
using Crm.Access.Telemetry;
using Crm.Mediator;
using Crm.Mediator.Contracts.Access;
using Crm.SharedKernel.Security;
using Crm.Testing.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crm.Access.Tests.Persistence;

/// <summary>Adapts the Access outbox, relay and inbox to the shared conformance suite.</summary>
internal sealed class AccessOutboxHarness(AccessDatabase database, TimeProvider clock, IMeterFactory meters) : IOutboxHarness
{
    private const string ConformanceItemName = "Outbox conformance";

    public string ConnectionString => database.ConnectionString;

    public string Schema => AccessDbContext.Schema;

    public string TelemetryName => AccessTelemetry.Name;

    public Task ResetAsync() => database.ResetAsync();

    public async Task DeliverToInboxSubscriberAsync(MessageEnvelope envelope, bool fail, CancellationToken cancellationToken)
    {
        await using var db = database.CreateDbContext();
        var inbox = new Inbox(db, clock);
        if (!await inbox.TryReceiveAsync(envelope, "OutboxConformance", cancellationToken))
        {
            return;
        }

        db.Users.Add(new User(Guid.CreateVersion7(), InboxItemName(envelope.MessageId), null, clock.GetUtcNow()));
        if (fail)
        {
            throw new InvalidOperationException("The conformance subscriber failed before saving.");
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> CountInboxSubscriberChangesAsync(Guid messageId, CancellationToken cancellationToken)
    {
        var name = InboxItemName(messageId);
        await using var db = database.CreateDbContext();
        return await db.Users.CountAsync(u => u.DisplayName == name, cancellationToken);
    }

    private static string InboxItemName(Guid messageId) => $"Inbox {messageId}";

    public async Task<int> RunRelayOnceAsync(IEventPublisher publisher, CancellationToken cancellationToken)
    {
        await using var services = new ServiceCollection().AddSingleton(publisher).BuildServiceProvider();
        await using var db = database.CreateDbContext();
        var relay = new AccessOutboxRelay(
            db, services.GetRequiredService<IServiceScopeFactory>(), clock, new PostgresDistributedLock(database.ConnectionString), new OutboxMetrics(meters), NullLogger<AccessOutboxRelay>.Instance);
        return await relay.RunOnceAsync(cancellationToken);
    }

    public async Task<Guid> SaveChangeWithEventAsync(bool commit, CancellationToken cancellationToken)
    {
        await using var db = database.CreateDbContext();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var user = new User(Guid.CreateVersion7(), ConformanceItemName, null, clock.GetUtcNow());
        db.Users.Add(user);
        var messageId = new Outbox(db, new TestMessageContext(), CurrentUser.Anonymous, clock)
            .Enqueue(new AccessUserCreated(user.Id, "outbox-conformance"));
        await db.SaveChangesAsync(cancellationToken);

        if (commit)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        else
        {
            await transaction.RollbackAsync(cancellationToken);
        }

        return messageId;
    }

    public async Task<int> CountChangedEntitiesAsync(CancellationToken cancellationToken)
    {
        await using var db = database.CreateDbContext();
        return await db.Users.CountAsync(u => u.DisplayName == ConformanceItemName, cancellationToken);
    }

    public async Task<OutboxMessageState?> FindOutboxMessageAsync(Guid messageId, CancellationToken cancellationToken)
    {
        await using var db = database.CreateDbContext();
        return await db.OutboxMessages.AsNoTracking()
            .Where(m => m.MessageId == messageId)
            .Select(m => new OutboxMessageState(m.MessageId, m.Attempts, m.NextAttemptAt, m.ProcessedAt, m.DeadLetteredAt))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
