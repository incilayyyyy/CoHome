using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> builder)
    {
        builder.Property(i => i.Name).IsRequired().HasMaxLength(100);
        builder.Property(i => i.Unit).IsRequired().HasMaxLength(20);
        builder.Property(i => i.Quantity).HasPrecision(10, 2);
        builder.Property(i => i.MinQuantity).HasPrecision(10, 2);

        builder.HasOne(i => i.House).WithMany().HasForeignKey(i => i.HouseId);

        builder.Ignore(i => i.IsLow);
    }
}
