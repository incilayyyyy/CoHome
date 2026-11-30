using CoHome.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoHome.DataAccess.Configurations;

public class TaskAssignmentConfiguration : IEntityTypeConfiguration<TaskAssignment>
{
    public void Configure(EntityTypeBuilder<TaskAssignment> builder)
    {
        builder.HasOne(a => a.TaskTemplate)
            .WithMany(t => t.Assignments)
            .HasForeignKey(a => a.TaskTemplateId);

        builder.HasOne(a => a.AssignedUser)
            .WithMany(u => u.TaskAssignments)
            .HasForeignKey(a => a.AssignedUserId);

        // Takvim ekranı kişiye ve tarihe göre sorgular.
        builder.HasIndex(a => new { a.AssignedUserId, a.DueDate });
    }
}
