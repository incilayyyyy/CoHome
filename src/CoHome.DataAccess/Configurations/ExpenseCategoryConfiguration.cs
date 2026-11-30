using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class ExpenseCategoryConfiguration : IEntityTypeConfiguration<ExpenseCategory>
{
    public void Configure(EntityTypeBuilder<ExpenseCategory> builder)
    {
        builder.Property(c => c.Name).IsRequired().HasMaxLength(50);

        builder.HasOne(c => c.House).WithMany().HasForeignKey(c => c.HouseId);

        // Aynı evde aynı isimde iki kategori olmasın.
        builder.HasIndex(c => new { c.HouseId, c.Name }).IsUnique();
    }
}
