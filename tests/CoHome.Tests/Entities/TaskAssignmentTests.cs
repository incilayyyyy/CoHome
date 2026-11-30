using CoHome.Entities;
using CoHome.Entities.Enums;

namespace CoHome.Tests.Entities;

public class TaskAssignmentTests
{
    [Fact]
    public void MarkDone_OnDueDate_IsDone()
    {
        var assignment = new TaskAssignment { DueDate = new DateTime(2026, 12, 1) };

        assignment.MarkDone(new DateTime(2026, 12, 1, 20, 0, 0));

        Assert.Equal(AssignmentStatus.Done, assignment.Status);
    }

    [Fact]
    public void MarkDone_AfterDueDate_IsLate()
    {
        var assignment = new TaskAssignment { DueDate = new DateTime(2026, 12, 1) };

        assignment.MarkDone(new DateTime(2026, 12, 3, 10, 0, 0));

        Assert.Equal(AssignmentStatus.Late, assignment.Status);
    }
}
