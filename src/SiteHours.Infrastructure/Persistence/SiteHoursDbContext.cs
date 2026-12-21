using Microsoft.EntityFrameworkCore;
using SiteHours.Domain.Projects;
using SiteHours.Domain.Timesheets;
using SiteHours.Domain.Workers;

namespace SiteHours.Infrastructure.Persistence;

public sealed class SiteHoursDbContext(DbContextOptions<SiteHoursDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<CostCode> CostCodes => Set<CostCode>();
    public DbSet<Worker> Workers => Set<Worker>();
    public DbSet<Timesheet> Timesheets => Set<Timesheet>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Picks up every IEntityTypeConfiguration<T> class in this assembly.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SiteHoursDbContext).Assembly);
    }
}