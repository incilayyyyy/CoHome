using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.Property(r => r.Name).IsRequired().HasMaxLength(50);

        builder.HasOne(r => r.House)
            .WithMany(h => h.Rooms)
            .HasForeignKey(r => r.HouseId);

        builder.ToTable(t => t.HasCheckConstraint("CK_Rooms_Capacity", "[Capacity] BETWEEN 1 AND 4"));
    }
}
