using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Crm.Access.Persistence;

/// <summary>Lets make migration-add build the model without the host or a database (dotnet-ef never connects for "migrations add").</summary>
internal sealed class AccessDesignTimeDbContextFactory : IDesignTimeDbContextFactory<AccessDbContext>
{
    public AccessDbContext CreateDbContext(string[] args) =>
        new(AccessPersistence.Configure(new DbContextOptionsBuilder<AccessDbContext>(), "Host=design-time-only;Database=none").Options);
}
