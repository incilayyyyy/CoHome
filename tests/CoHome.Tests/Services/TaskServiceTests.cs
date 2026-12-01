using CoHome.Business.Distribution;
using CoHome.Business.Services;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using CoHome.Tests.TestInfrastructure;
using Microsoft.EntityFrameworkCore;
using static CoHome.Tests.TestInfrastructure.TestDatabase;

namespace CoHome.Tests.Services;

public class TaskServiceTests : IDisposable
{
    private static readonly DateTime Today = new(2026, 12, 3);
    private static readonly DateTime ExamWeekMonday = new(2026, 12, 7); // Can'ın final haftası 7-13 Aralık

    private readonly TestDatabase _db = new();

    private TaskService CreateService() =>
        new(_db.CreateUnitOfWork(), new ITaskDistributionStrategy[] { new LoadBalancedDistribution(), new RoundRobinDistribution() }, () => Today);

    [Fact]
    public async Task ProposeWeek_CreatesSlotsByRecurrence_AndSkipsResidentInExamWeek()
    {
        var service = CreateService();

        var result = await service.ProposeWeekAsync(Ayse, ExamWeekMonday, new LoadBalancedDistribution());

        // Banyo, mutfak, salon haftada bir (pazar) + çöpler iki günde bir (salı, perşembe, cumartesi) = 6 iş
        Assert.Equal(6, result.Assignments.Count);
        Assert.Equal(3, result.Assignments.Count(a => a.Slot.TaskName == "Çöpleri çıkarma"));
        Assert.DoesNotContain(result.Assignments, a => a.UserId == Can);
        Assert.Empty(result.Unassigned);
    }

    [Fact]
    public async Task ApplyProposal_SavesAssignmentsAsAuto()
    {
        var service = CreateService();
        var proposal = await service.ProposeWeekAsync(Ayse, ExamWeekMonday, new LoadBalancedDistribution());

        var count = await CreateService().ApplyProposalAsync(Ayse, proposal.Assignments);

        using var context = _db.CreateContext();
        Assert.Equal(count, context.TaskAssignments.Count(a => a.Source == AssignmentSource.Auto));

        // Aynı hafta tekrar önerilirse zaten atanmış işler listelenmez.
        var again = await CreateService().ProposeWeekAsync(Ayse, ExamWeekMonday, new LoadBalancedDistribution());
        Assert.Empty(again.Assignments);
    }

    [Fact]
    public async Task Resident_CannotProposeDistribution()
    {
        await Assert.ThrowsAsync<AuthorizationException>(() =>
            CreateService().ProposeWeekAsync(Burak, ExamWeekMonday, new LoadBalancedDistribution()));
    }

    [Fact]
    public async Task Complete_AfterDueDate_IsLate()
    {
        // 8 numaralı atama: Burak, çöpler, son gün 2 Aralık; bugün 3 Aralık.
        await CreateService().CompleteAsync(Burak, 8);

        using var context = _db.CreateContext();
        Assert.Equal(AssignmentStatus.Late, (await context.TaskAssignments.FindAsync(8))!.Status);
    }

    [Fact]
    public async Task Complete_SomeoneElsesTask_Throws()
    {
        await Assert.ThrowsAsync<AuthorizationException>(() => CreateService().CompleteAsync(Deniz, 8));
    }

    [Fact]
    public async Task AddAvailability_EndBeforeStart_Throws()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            CreateService().AddAvailabilityAsync(Burak, Today.AddDays(3), Today, AvailabilityType.Busy, null));
    }

    [Fact]
    public async Task AddTemplate_InvalidDifficulty_Throws()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            CreateService().AddTemplateAsync(Ayse, "Cam silme", null, difficulty: 7, estimatedMinutes: 30, recurrenceDays: 14));
    }

    [Fact]
    public async Task PastLoad_FavoursResidentWithLessRecentWork()
    {
        using var context = _db.CreateContext();
        var history = await context.TaskAssignments.Include(a => a.TaskTemplate).ToListAsync();

        // 30 Kasım haftası için: Burak 22 Kasım'da (iki hafta önce, ağırlık 0,75) banyoyu (12 puan) yaptı,
        // Ayşe 24 Kasım'da (geçen hafta, ağırlık 1) çöpleri (0,67 puan) çıkardı.
        var load = TaskService.CalculatePastLoad([Ayse, Burak, Can, Deniz], history.Where(a => a.DueDate < new DateTime(2026, 11, 30)), new DateTime(2026, 11, 30));

        Assert.True(load[Burak] > load[Ayse]);
        Assert.Equal(9m, load[Burak]);
    }

    public void Dispose() => _db.Dispose();
}
