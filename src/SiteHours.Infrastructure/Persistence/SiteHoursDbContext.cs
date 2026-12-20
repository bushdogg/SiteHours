using Microsoft.EntityFrameworkCore;

namespace SiteHours.Infrastructure.Persistence;

public sealed class SiteHoursDbContext(DbContextOptions<SiteHoursDbContext> options) : DbContext(options)
{
    // DbSets are added in session 1 alongside the domain model (see docs/domain.md).

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Entity mappings live in IEntityTypeConfiguration<T> classes in this assembly, not in the domain.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SiteHoursDbContext).Assembly);
    }
}
