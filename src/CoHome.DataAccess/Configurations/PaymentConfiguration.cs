using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.Property(p => p.Note).HasMaxLength(250);

        builder.HasOne(p => p.House).WithMany().HasForeignKey(p => p.HouseId);

        // Users tablosuna iki ayrı ilişki: gönderen ve alan.
        builder.HasOne(p => p.FromUser).WithMany().HasForeignKey(p => p.FromUserId);
        builder.HasOne(p => p.ToUser).WithMany().HasForeignKey(p => p.ToUserId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0");
            t.HasCheckConstraint("CK_Payments_DifferentUsers", "[FromUserId] <> [ToUserId]");
        });
    }
}
