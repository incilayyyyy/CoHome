using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class HarmonyScoreConfiguration : IEntityTypeConfiguration<HarmonyScore>
{
    public void Configure(EntityTypeBuilder<HarmonyScore> builder)
    {
        // Bileşenler 0-1 arası, toplam 0-100 arası.
        builder.Property(s => s.PaymentScore).HasPrecision(4, 3);
        builder.Property(s => s.TaskScore).HasPrecision(4, 3);
        builder.Property(s => s.StockScore).HasPrecision(4, 3);
        builder.Property(s => s.TotalScore).HasPrecision(5, 2);

        builder.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId);

        // Bir sakinin her ay için tek skoru olur.
        builder.HasIndex(s => new { s.UserId, s.Year, s.Month }).IsUnique();

        builder.ToTable(t => t.HasCheckConstraint("CK_HarmonyScores_Month", "[Month] BETWEEN 1 AND 12"));
    }
}
