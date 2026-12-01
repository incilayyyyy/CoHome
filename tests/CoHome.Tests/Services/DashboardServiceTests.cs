using CoHome.Business.Balances;
using CoHome.Business.Models;
using CoHome.Business.Services;
using CoHome.Tests.TestInfrastructure;
using static CoHome.Tests.TestInfrastructure.TestDatabase;

namespace CoHome.Tests.Services;

public class DashboardServiceTests : IDisposable
{
    private readonly TestDatabase _db = new();

    private Task<DashboardSummary> SummaryFor(int userId, DateTime now)
    {
        var unitOfWork = _db.CreateUnitOfWork();
        return new DashboardService(unitOfWork, new BalanceService(unitOfWork, new DebtSimplifier()), () => now)
            .GetSummaryAsync(userId);
    }

    [Fact]
    public async Task Ayse_SeesBalanceTransfersAndTasks()
    {
        var summary = await SummaryFor(Ayse, new DateTime(2026, 12, 1, 9, 0, 0));

        Assert.Equal("Moda Öğrenci Evi", summary.HouseName);
        Assert.True(summary.IsAdmin);
        Assert.Equal(330m, summary.MyBalance);

        // Ayşe'ye iki ödeme gelecek: Deniz 270, Can 60. Can → Burak ödemesi onu ilgilendirmez.
        Assert.Equal(2, summary.MyTransfers.Count);
        Assert.All(summary.MyTransfers, t => Assert.Equal(Ayse, t.ToUserId));
        Assert.Contains(summary.MyTransfers, t => t.FromName == "Deniz Arslan" && t.Amount == 270m);

        var task = Assert.Single(summary.MyUpcomingTasks);
        Assert.Equal("Salonu süpürme", task.TaskName);
        Assert.False(task.IsOverdue);
    }

    [Fact]
    public async Task HouseInfo_StockPostsAndMonthSpending()
    {
        var summary = await SummaryFor(Burak, new DateTime(2026, 12, 1));

        Assert.Equal(new[] { "Tuvalet kağıdı" }, summary.LowStockItems);
        Assert.Equal(2, summary.OpenShoppingItemCount);
        Assert.Equal(3, summary.OpenPostCount);
        Assert.Equal("Şikayet", summary.RecentPosts[0].Type);   // en yeni gönderi önce
        Assert.Equal(0m, summary.HouseSpentThisMonth);           // Aralık'ta henüz gider yok
        Assert.Null(summary.MyLastScore);
    }

    [Fact]
    public async Task MonthSpending_UsesCurrentMonth()
    {
        var summary = await SummaryFor(Deniz, new DateTime(2026, 11, 28));

        Assert.Equal(1940m, summary.HouseSpentThisMonth);
        Assert.Equal(470m, summary.MySpentShareThisMonth);
    }

    [Fact]
    public async Task OverdueTask_IsFlagged()
    {
        // Burak'ın çöp görevi 2 Aralık'taydı.
        var summary = await SummaryFor(Burak, new DateTime(2026, 12, 3));

        Assert.Equal(1, summary.MyOverdueTaskCount);
        Assert.True(summary.MyUpcomingTasks.Single(t => t.TaskName == "Çöpleri çıkarma").IsOverdue);
    }

    [Fact]
    public async Task LastScore_IsShownAfterCalculation()
    {
        await new HarmonyScoreService(_db.CreateUnitOfWork(), new CoHome.Business.Scoring.HarmonyScoreCalculator())
            .CalculateMonthAsync(Ayse, 2026, 11);

        var summary = await SummaryFor(Deniz, new DateTime(2026, 12, 1));

        Assert.Equal(77.04m, summary.MyLastScore);
        Assert.Equal("Kasım 2026", summary.LastScorePeriod);
    }

    [Fact]
    public async Task Charts_ShowLastSixMonthsAndCategories()
    {
        var summary = await SummaryFor(Can, new DateTime(2026, 12, 15));

        Assert.Equal(DashboardService.ChartMonths, summary.MonthlySpending.Count);
        Assert.Equal("Tem", summary.MonthlySpending[0].Label);    // Temmuz'dan Aralık'a
        Assert.Equal("Ara", summary.MonthlySpending[^1].Label);
        Assert.Equal(1940m, summary.MonthlySpending.Single(m => m.Month == 11).Amount);
        Assert.Equal(0m, summary.MonthlySpending[^1].Amount);

        Assert.Equal("Faturalar", summary.CategorySpending[0].Category);
        Assert.Equal(1200m, summary.CategorySpending[0].Amount);
        Assert.Equal(1940m, summary.CategorySpending.Sum(c => c.Amount));
    }

    [Fact]
    public async Task Charts_OldExpensesFallOutOfWindow()
    {
        var summary = await SummaryFor(Can, new DateTime(2027, 6, 1));

        Assert.All(summary.MonthlySpending, m => Assert.Equal(0m, m.Amount));
        Assert.Empty(summary.CategorySpending);
    }

    [Fact]
    public async Task HouseScores_ShowLatestMonthForEveryone()
    {
        var summary = await SummaryFor(Burak, new DateTime(2026, 12, 1));
        Assert.Empty(summary.LatestHouseScores);

        await new HarmonyScoreService(_db.CreateUnitOfWork(), new CoHome.Business.Scoring.HarmonyScoreCalculator())
            .CalculateMonthAsync(Ayse, 2026, 11);
        summary = await SummaryFor(Burak, new DateTime(2026, 12, 1));

        Assert.Equal(4, summary.LatestHouseScores.Count);
        Assert.Equal("Ayşe Yılmaz", summary.LatestHouseScores[0].FullName);
        Assert.Equal(100m, summary.LatestHouseScores[0].Score);
        Assert.True(summary.LatestHouseScores.Zip(summary.LatestHouseScores.Skip(1)).All(p => p.First.Score >= p.Second.Score));
    }

    public void Dispose() => _db.Dispose();
}
