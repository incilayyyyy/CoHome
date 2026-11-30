using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class TaskTemplateConfiguration : IEntityTypeConfiguration<TaskTemplate>
{
    public void Configure(EntityTypeBuilder<TaskTemplate> builder)
    {
        builder.Property(t => t.Name).IsRequired().HasMaxLength(100);
        builder.Property(t => t.Description).HasMaxLength(500);

        builder.HasOne(t => t.House).WithMany().HasForeignKey(t => t.HouseId);

        builder.Ignore(t => t.Points);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_TaskTemplates_Difficulty", "[Difficulty] BETWEEN 1 AND 5");
            t.HasCheckConstraint("CK_TaskTemplates_EstimatedMinutes", "[EstimatedMinutes] > 0");
            t.HasCheckConstraint("CK_TaskTemplates_RecurrenceDays", "[RecurrenceDays] > 0");
        });
    }
}
