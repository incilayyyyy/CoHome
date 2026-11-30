using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class PostConfiguration : IEntityTypeConfiguration<Post>
{
    public void Configure(EntityTypeBuilder<Post> builder)
    {
        builder.ToTable("Posts");

        // Table-Per-Hierarchy: üç alt sınıf tek tabloda, PostType sütunu hangisi olduğunu söyler.
        builder.HasDiscriminator<string>("PostType")
            .HasValue<Announcement>("Announcement")
            .HasValue<MaintenanceRequest>("Maintenance")
            .HasValue<Complaint>("Complaint");
        builder.Property<string>("PostType").HasMaxLength(20);

        builder.Property(p => p.Title).IsRequired().HasMaxLength(150);
        builder.Property(p => p.Body).IsRequired().HasMaxLength(2000);

        builder.HasOne(p => p.House).WithMany().HasForeignKey(p => p.HouseId);
        builder.HasOne(p => p.AuthorUser).WithMany().HasForeignKey(p => p.AuthorUserId);

        builder.Ignore(p => p.DisplayType);
    }
}

public class ComplaintConfiguration : IEntityTypeConfiguration<Complaint>
{
    public void Configure(EntityTypeBuilder<Complaint> builder)
    {
        builder.HasOne(c => c.TargetUser).WithMany().HasForeignKey(c => c.TargetUserId);
    }
}
