using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.Property(e => e.Title).IsRequired().HasMaxLength(150);

        builder.HasOne(e => e.House).WithMany().HasForeignKey(e => e.HouseId);

        builder.HasOne(e => e.PaidByUser).WithMany().HasForeignKey(e => e.PaidByUserId);

        builder.HasOne(e => e.Category)
            .WithMany(c => c.Expenses)
            .HasForeignKey(e => e.CategoryId);

        // Fiş ile gider arasında bire-bir ilişki: bir fiş en fazla bir gidere dönüşür.
        builder.HasOne(e => e.Receipt)
            .WithOne(r => r.Expense)
            .HasForeignKey<Expense>(e => e.ReceiptId);

        // Kalemler ve paylar private listelerde tutulur; EF Core bu alanları kullansın.
        builder.HasMany(e => e.Items)
            .WithOne(i => i.Expense)
            .HasForeignKey(i => i.ExpenseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Items).HasField("_items");

        builder.HasMany(e => e.Shares)
            .WithOne(s => s.Expense)
            .HasForeignKey(s => s.ExpenseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Shares).HasField("_shares");

        builder.ToTable(t => t.HasCheckConstraint("CK_Expenses_TotalAmount", "[TotalAmount] > 0"));
    }
}
