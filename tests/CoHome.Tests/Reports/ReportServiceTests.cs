using CoHome.AI.Clients;
using CoHome.AI.Core;
using CoHome.AI.Reports;
using CoHome.Business.Balances;
using CoHome.Business.Reports;
using CoHome.Business.Scoring;
using CoHome.Business.Services;
using CoHome.Entities.Exceptions;
using CoHome.Tests.TestInfrastructure;
using static CoHome.Tests.TestInfrastructure.TestDatabase;

namespace CoHome.Tests.Reports;

public class ReportServiceTests : IDisposable
{
    private static readonly DateTime Today = new(2026, 12, 1, 10, 0, 0);

    private readonly TestDatabase _db = new();

    private ReportService CreateService(IReportSummarizer? summarizer = null)
    {
        var unitOfWork = _db.CreateUnitOfWork();
        return new ReportService(unitOfWork,
            new BalanceService(unitOfWork, new DebtSimplifier()),
            new HarmonyScoreService(unitOfWork, new HarmonyScoreCalculator()),
            summarizer, () => Today);
    }

    [Fact]
    public async Task November_TotalsAndCategories()
    {
        var report = await CreateService().BuildMonthlyReportAsync(Burak, 2026, 11, includeAiSummary: false);

        Assert.Equal("Kasım 2026", report.PeriodName);
        Assert.Equal("Moda Öğrenci Evi", report.HouseName);
        Assert.Equal(1940m, report.TotalSpent);
        Assert.Equal(4, report.ExpenseCount);
        Assert.Equal(0m, report.PreviousMonthTotal);
        Assert.Null(report.ChangeFromPreviousMonthPercent);

        Assert.Equal(new[] { "Faturalar", "Market", "Temizlik" }, report.Categories.Select(c => c.Category));
        Assert.Equal(1200m, report.Categories[0].Amount);
        Assert.Equal(61.9m, report.Categories[0].Percent);
        Assert.Equal(100m, report.Categories.Sum(c => c.Percent));
    }

    [Fact]
    public async Task November_ResidentLines()
    {
        var report = await CreateService().BuildMonthlyReportAsync(Ayse, 2026, 11, includeAiSummary: false);

        var ayse = report.Residents.Single(r => r.UserId == Ayse);
        Assert.Equal(1060m, ayse.Paid);
        Assert.Equal(530m, ayse.Share);
        Assert.Equal(330m, ayse.BalanceAtMonthEnd);
        Assert.Equal(100m, ayse.HarmonyScore);

        var can = report.Residents.Single(r => r.UserId == Can);
        Assert.Equal(1, can.TasksAssigned);
        Assert.Equal(1, can.TasksLate);
        Assert.Equal(0m, can.OnTimePercent);

        var deniz = report.Residents.Single(r => r.UserId == Deniz);
        Assert.Equal(0m, deniz.Paid);
        Assert.Equal(-270m, deniz.BalanceAtMonthEnd);
        Assert.Equal(77.04m, deniz.HarmonyScore);

        Assert.Equal(0m, report.Residents.Sum(r => r.BalanceAtMonthEnd));
    }

    [Fact]
    public async Task November_TransfersTasksAndStock()
    {
        var report = await CreateService().BuildMonthlyReportAsync(Ayse, 2026, 11, includeAiSummary: false);

        Assert.Equal(3, report.Transfers.Count);
        Assert.Contains(new ReportTransferLine("Deniz Arslan", "Ayşe Yılmaz", 270m), report.Transfers);

        // Yalnızca Kasım'da son tarihi olan 4 görev; Aralık görevleri rapora girmez.
        Assert.Equal(4, report.Tasks.Count);
        Assert.Contains(report.Tasks, t => t.TaskName == "Mutfak temizliği" && t.Status == "Geç yapıldı");

        Assert.Single(report.LowStockItems);
        Assert.StartsWith("Tuvalet kağıdı", report.LowStockItems[0]);
    }

    [Fact]
    public async Task BalancesAtMonthEnd_IgnoreLaterPayments()
    {
        // Aralık'ta Deniz borcunu kapatsa bile Kasım raporundaki ay sonu bakiyesi değişmemeli.
        var unitOfWork = _db.CreateUnitOfWork();
        var payment = await new PaymentService(unitOfWork, () => Today).CreatePaymentAsync(Deniz, Ayse, 270m, date: new DateTime(2026, 12, 1));
        await new PaymentService(_db.CreateUnitOfWork(), () => Today).ConfirmPaymentAsync(Ayse, payment.Id);

        var report = await CreateService().BuildMonthlyReportAsync(Ayse, 2026, 11, includeAiSummary: false);

        Assert.Equal(-270m, report.Residents.Single(r => r.UserId == Deniz).BalanceAtMonthEnd);
    }

    [Fact]
    public async Task EmptyMonth_ProducesEmptyReport()
    {
        var report = await CreateService().BuildMonthlyReportAsync(Ayse, 2026, 10, includeAiSummary: false);

        Assert.Equal(0m, report.TotalSpent);
        Assert.Empty(report.Expenses);
        Assert.Empty(report.Categories);
        Assert.Empty(report.Tasks);
    }

    [Fact]
    public async Task FutureMonth_IsRejected()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            CreateService().BuildMonthlyReportAsync(Ayse, 2027, 1, includeAiSummary: false));
    }

    [Fact]
    public async Task AiSummary_IsAddedInDemoMode()
    {
        var report = await CreateService(new AiReportSummarizer(new FakeAiClient())).BuildMonthlyReportAsync(Ayse, 2026, 11);

        Assert.True(report.HasAiSummary);
        Assert.False(string.IsNullOrWhiteSpace(report.AiAdvice));
        Assert.Equal("Demo/demo-mode", report.AiModelName);
        Assert.Null(report.AiError);
    }

    [Fact]
    public async Task AiFailure_ReportIsStillCreated()
    {
        var report = await CreateService(new FailingSummarizer()).BuildMonthlyReportAsync(Ayse, 2026, 11);

        Assert.False(report.HasAiSummary);
        Assert.Equal("Servis kapalı", report.AiError);
        Assert.Equal(1940m, report.TotalSpent);
    }

    private class FailingSummarizer : IReportSummarizer
    {
        public Task<ReportSummary> SummarizeAsync(ReportSummaryInput input, CancellationToken cancellationToken = default) =>
            throw new AiServiceException("Servis kapalı");
    }

    public void Dispose() => _db.Dispose();
}
