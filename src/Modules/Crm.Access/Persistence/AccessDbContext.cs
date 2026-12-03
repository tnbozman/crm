using Crm.Access.Models;
using Crm.Access.Persistence.Messaging;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Crm.Access.Persistence;

/// <summary>
/// The module's only DbContext, in its own schema (ADR-013). ASP.NET Core Identity's user store (users, external logins,
/// claims, tokens; no role tables: roles come from the identity provider at each sign-in).
/// </summary>
internal sealed class AccessDbContext(DbContextOptions<AccessDbContext> options) : IdentityUserContext<User, Guid>(options)
{
    public const string Schema = "access";

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AccessDbContext).Assembly);
    }
}
