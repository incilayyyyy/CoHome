using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class ExpenseItemConfiguration : IEntityTypeConfiguration<ExpenseItem>
{
    public void Configure(EntityTypeBuilder<ExpenseItem> builder)
    {
        builder.Property(i => i.Name).IsRequired().HasMaxLength(150);
        builder.Property(i => i.Quantity).HasPrecision(10, 3);

        builder.HasOne(i => i.OwnerUser).WithMany().HasForeignKey(i => i.OwnerUserId);
    }
}
