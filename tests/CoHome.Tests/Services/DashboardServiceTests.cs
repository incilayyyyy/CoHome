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

    public void Dispose() => _db.Dispose();
}
