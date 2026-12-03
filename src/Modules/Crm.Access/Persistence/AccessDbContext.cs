using Crm.Access.Models;
using Crm.Access.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Crm.Access.Persistence;

/// <summary>The module's only DbContext, in its own schema (ADR-013). Its migrations history lives in that schema too.</summary>
internal sealed class AccessDbContext(DbContextOptions<AccessDbContext> options) : DbContext(options)
{
    public const string Schema = "access";

    public DbSet<Item> Items => Set<Item>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AccessDbContext).Assembly);
    }
}
