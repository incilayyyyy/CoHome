using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class ReceiptConfiguration : IEntityTypeConfiguration<Receipt>
{
    public void Configure(EntityTypeBuilder<Receipt> builder)
    {
        builder.Property(r => r.ImagePath).IsRequired().HasMaxLength(260);
        builder.Property(r => r.StoreName).HasMaxLength(100);

        builder.HasOne(r => r.House).WithMany().HasForeignKey(r => r.HouseId);
        builder.HasOne(r => r.UploadedByUser).WithMany().HasForeignKey(r => r.UploadedByUserId);
    }
}
