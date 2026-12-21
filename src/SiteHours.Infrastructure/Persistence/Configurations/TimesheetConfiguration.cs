using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SiteHours.Domain.Projects;
using SiteHours.Domain.Timesheets;
using SiteHours.Domain.Workers;

namespace SiteHours.Infrastructure.Persistence.Configurations;

public sealed class TimesheetConfiguration : IEntityTypeConfiguration<Timesheet>
{
    public void Configure(EntityTypeBuilder<Timesheet> builder)
    {
        builder.ToTable("Timesheets");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.RejectionReason).HasMaxLength(500);

        // R1: one timesheet per worker per week, enforced by the database.
        builder.HasIndex(t => new { t.WorkerId, t.WeekStarting }).IsUnique();

        builder.HasOne<Worker>().WithMany()
            .HasForeignKey(t => t.WorkerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Worker>().WithMany()
            .HasForeignKey(t => t.ReviewedById)
            .OnDelete(DeleteBehavior.Restrict);

        // Lines belong to the timesheet: deleting a timesheet deletes its lines.
        builder.HasMany(t => t.Lines).WithOne()
            .HasForeignKey("TimesheetId")
            .OnDelete(DeleteBehavior.Cascade);

        // Lines is read-only on the entity; EF reads and writes the private _lines field.
        builder.Navigation(t => t.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class TimesheetLineConfiguration : IEntityTypeConfiguration<TimesheetLine>
{
    public void Configure(EntityTypeBuilder<TimesheetLine> builder)
    {
        builder.ToTable("TimesheetLines");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Hours).HasPrecision(4, 2);
        builder.Property(l => l.RateAtApproval).HasPrecision(10, 2);
        builder.Property(l => l.Notes).HasMaxLength(TimesheetLine.NotesMaxLength);

        builder.HasOne<CostCode>().WithMany()
            .HasForeignKey(l => l.CostCodeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}