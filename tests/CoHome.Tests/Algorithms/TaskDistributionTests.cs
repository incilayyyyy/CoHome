using CoHome.Business.Distribution;

namespace CoHome.Tests.Algorithms;

public class TaskDistributionTests
{
    private static readonly DateTime Monday = new(2026, 12, 7);

    private static TaskSlot Slot(int id, decimal points, int dayOffset = 6) =>
        new(id, $"Görev {id}", Monday.AddDays(dayOffset), points);

    [Fact]
    public void LoadBalanced_GivesHardestTaskToLeastLoadedResident()
    {
        var input = new DistributionInput
        {
            Slots = [Slot(1, 2m), Slot(2, 12m)],
            ResidentIds = [1, 2, 3],
            PastLoad = new Dictionary<int, decimal> { [1] = 10m, [2] = 0m, [3] = 5m }
        };

        var result = new LoadBalancedDistribution().Distribute(input);

        Assert.Equal(2, result.Assignments.Single(a => a.Slot.TaskTemplateId == 2).UserId);
        Assert.Equal(3, result.Assignments.Single(a => a.Slot.TaskTemplateId == 1).UserId);
    }

    [Fact]
    public void LoadBalanced_SkipsResidentInExamWeek()
    {
        var input = new DistributionInput
        {
            Slots = [Slot(1, 5m), Slot(2, 5m), Slot(3, 5m)],
            ResidentIds = [1, 2, 3],
            Unavailable = [new UnavailablePeriod(2, Monday, Monday.AddDays(6))]
        };

        var result = new LoadBalancedDistribution().Distribute(input);

        Assert.DoesNotContain(result.Assignments, a => a.UserId == 2);
        Assert.Equal(3, result.Assignments.Count);
    }

    [Fact]
    public void LoadBalanced_NobodyAvailable_TaskStaysUnassigned()
    {
        var input = new DistributionInput
        {
            Slots = [Slot(1, 5m)],
            ResidentIds = [1],
            Unavailable = [new UnavailablePeriod(1, Monday, Monday.AddDays(6))]
        };

        var result = new LoadBalancedDistribution().Distribute(input);

        Assert.Empty(result.Assignments);
        Assert.Single(result.Unassigned);
    }

    [Fact]
    public void LoadBalanced_SameTaskNotThreeWeeksInARow()
    {
        // Kişi 1'in yükü en düşük ama görev 1'i son iki hafta o yaptı.
        var input = new DistributionInput
        {
            Slots = [Slot(1, 5m)],
            ResidentIds = [1, 2],
            PastLoad = new Dictionary<int, decimal> { [1] = 0m, [2] = 20m },
            RecentAssignees = new Dictionary<int, IReadOnlyList<int>> { [1] = [1, 1] }
        };

        var result = new LoadBalancedDistribution().Distribute(input);

        Assert.Equal(2, result.Assignments.Single().UserId);
    }

    [Fact]
    public void LoadBalanced_SpreadsLoadEvenly()
    {
        var input = new DistributionInput
        {
            Slots = [Slot(1, 4m), Slot(2, 4m), Slot(3, 4m), Slot(4, 4m)],
            ResidentIds = [1, 2]
        };

        var result = new LoadBalancedDistribution().Distribute(input);

        Assert.Equal(8m, result.FinalLoad[1]);
        Assert.Equal(8m, result.FinalLoad[2]);
    }

    [Fact]
    public void RoundRobin_RotatesAndSkipsUnavailable()
    {
        var input = new DistributionInput
        {
            Slots = [Slot(1, 1m, 0), Slot(2, 1m, 1), Slot(3, 1m, 2)],
            ResidentIds = [1, 2, 3],
            Unavailable = [new UnavailablePeriod(2, Monday.AddDays(1), Monday.AddDays(1))]
        };

        var result = new RoundRobinDistribution().Distribute(input);

        Assert.Equal(new[] { 1, 3, 2 }, result.Assignments.Select(a => a.UserId).ToArray());
    }
}
