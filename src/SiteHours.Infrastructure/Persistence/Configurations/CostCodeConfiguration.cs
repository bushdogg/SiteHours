using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SiteHours.Domain.Projects;

namespace SiteHours.Infrastructure.Persistence.Configurations;

public sealed class CostCodeConfiguration : IEntityTypeConfiguration<CostCode>
{
    public void Configure(EntityTypeBuilder<CostCode> builder)
    {
        builder.ToTable("CostCodes");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Code).HasMaxLength(30).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(200).IsRequired();

        // A code is unique within its project, not globally.
        builder.HasIndex(c => new { c.ProjectId, c.Code }).IsUnique();

        builder.HasOne<Project>().WithMany()
            .HasForeignKey(c => c.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}