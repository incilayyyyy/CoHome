using CoHome.Entities.Common;
using CoHome.Entities.Enums;

namespace CoHome.Entities;

/// <summary>
/// Bir görevin belirli bir tarihte belirli bir sakine verilmesi.
/// </summary>
public class TaskAssignment : BaseEntity
{
    public int TaskTemplateId { get; set; }
    public TaskTemplate? TaskTemplate { get; set; }

    public int AssignedUserId { get; set; }
    public User? AssignedUser { get; set; }

    public DateTime DueDate { get; set; }

    public AssignmentStatus Status { get; set; } = AssignmentStatus.Planned;

    public DateTime? CompletedAt { get; set; }

    public AssignmentSource Source { get; set; } = AssignmentSource.Manual;

    public void MarkDone(DateTime completedAt)
    {
        CompletedAt = completedAt;
        Status = completedAt.Date <= DueDate.Date ? AssignmentStatus.Done : AssignmentStatus.Late;
    }
}
