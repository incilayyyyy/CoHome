using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(u => u.FullName).IsRequired().HasMaxLength(100);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(150);
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(100);
        builder.Property(u => u.Phone).HasMaxLength(20);

        builder.HasIndex(u => u.Email).IsUnique();

        builder.HasOne(u => u.House)
            .WithMany(h => h.Users)
            .HasForeignKey(u => u.HouseId);

        builder.HasOne(u => u.Room)
            .WithMany(r => r.Users)
            .HasForeignKey(u => u.RoomId);

        // Hesaplanan özellik, veritabanında sütunu yok.
        builder.Ignore(u => u.IsAdmin);
    }
}
