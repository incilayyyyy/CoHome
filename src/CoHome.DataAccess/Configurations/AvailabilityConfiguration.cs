using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class AvailabilityConfiguration : IEntityTypeConfiguration<Availability>
{
    public void Configure(EntityTypeBuilder<Availability> builder)
    {
        builder.Property(a => a.Note).HasMaxLength(250);

        builder.HasOne(a => a.User)
            .WithMany(u => u.Availabilities)
            .HasForeignKey(a => a.UserId);

        builder.ToTable(t => t.HasCheckConstraint("CK_Availabilities_Dates", "[EndDate] >= [StartDate]"));
    }
}
