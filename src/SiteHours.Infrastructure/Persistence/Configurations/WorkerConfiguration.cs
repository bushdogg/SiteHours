using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SiteHours.Domain.Workers;

namespace SiteHours.Infrastructure.Persistence.Configurations;

public sealed class WorkerConfiguration : IEntityTypeConfiguration<Worker>
{
    public void Configure(EntityTypeBuilder<Worker> builder)
    {
        builder.ToTable("Workers");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.EmployeeNumber).HasMaxLength(20).IsRequired();
        builder.HasIndex(w => w.EmployeeNumber).IsUnique();

        builder.Property(w => w.FullName).HasMaxLength(200).IsRequired();
        builder.Property(w => w.Role).HasConversion<string>().HasMaxLength(20);
        builder.Property(w => w.HourlyRate).HasPrecision(10, 2);

        // Self-reference: a worker's supervisor is another worker.
        builder.HasOne<Worker>().WithMany()
            .HasForeignKey(w => w.SupervisorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}