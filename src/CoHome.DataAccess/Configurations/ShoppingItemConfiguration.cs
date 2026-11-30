using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class ShoppingItemConfiguration : IEntityTypeConfiguration<ShoppingItem>
{
    public void Configure(EntityTypeBuilder<ShoppingItem> builder)
    {
        builder.Property(s => s.Name).IsRequired().HasMaxLength(100);
        builder.Property(s => s.Quantity).HasPrecision(10, 2);

        builder.HasOne(s => s.House).WithMany().HasForeignKey(s => s.HouseId);
        builder.HasOne(s => s.InventoryItem).WithMany().HasForeignKey(s => s.InventoryItemId);
        builder.HasOne(s => s.Expense).WithMany().HasForeignKey(s => s.ExpenseId);

        // Users tablosuna iki ayrı ilişki: isteyen ve satın alan.
        builder.HasOne(s => s.RequestedByUser).WithMany().HasForeignKey(s => s.RequestedByUserId);
        builder.HasOne(s => s.BoughtByUser).WithMany().HasForeignKey(s => s.BoughtByUserId);
    }
}
