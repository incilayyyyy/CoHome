using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class MediationResultConfiguration : IEntityTypeConfiguration<MediationResult>
{
    public void Configure(EntityTypeBuilder<MediationResult> builder)
    {
        builder.Property(m => m.Summary).IsRequired().HasMaxLength(2000);
        builder.Property(m => m.ModelName).HasMaxLength(50);

        builder.HasOne(m => m.Complaint)
            .WithMany(c => c.MediationResults)
            .HasForeignKey(m => m.ComplaintId);

        builder.HasOne(m => m.AppliedByUser).WithMany().HasForeignKey(m => m.AppliedByUserId);

        builder.Ignore(m => m.IsApplied);
    }
}
