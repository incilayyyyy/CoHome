using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class HouseConfiguration : IEntityTypeConfiguration<House>
{
    public void Configure(EntityTypeBuilder<House> builder)
    {
        builder.Property(h => h.Name).IsRequired().HasMaxLength(100);
        builder.Property(h => h.Address).HasMaxLength(250);
        builder.Property(h => h.InviteCode).IsRequired().HasMaxLength(6).IsFixedLength();
        builder.Property(h => h.Currency).IsRequired().HasMaxLength(3);

        builder.HasIndex(h => h.InviteCode).IsUnique();
    }
}
