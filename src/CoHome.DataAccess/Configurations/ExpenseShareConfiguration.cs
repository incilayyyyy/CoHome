using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class ExpenseShareConfiguration : IEntityTypeConfiguration<ExpenseShare>
{
    public void Configure(EntityTypeBuilder<ExpenseShare> builder)
    {
        builder.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId);

        // Bir sakinin aynı giderde tek bir payı olur.
        builder.HasIndex(s => new { s.ExpenseId, s.UserId }).IsUnique();

        builder.ToTable(t => t.HasCheckConstraint("CK_ExpenseShares_ShareAmount", "[ShareAmount] >= 0"));
    }
}
