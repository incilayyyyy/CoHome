using CoHome.Business.Balances;
using CoHome.Business.Scoring;
using CoHome.Business.Services;
using CoHome.Tests.TestInfrastructure;
using static CoHome.Tests.TestInfrastructure.TestDatabase;

namespace CoHome.Tests.Services;

public class BalanceAndScoreServiceTests : IDisposable
{
    private readonly TestDatabase _db = new();

    [Fact]
    public async Task DemoHouseBalances_AreCorrectAndSumToZero()
    {
        // Ayşe 1060 ödedi, payı 530, Deniz'den 200 aldı → +330
        // Burak 480 ödedi, payı 470 → +10 | Can 400 ödedi, payı 470 → −70 | Deniz payı 470, 200 ödedi → −270
        var balances = await new BalanceService(_db.CreateUnitOfWork(), new DebtSimplifier()).GetBalancesAsync(Burak);

        Assert.Equal(330m, balances[Ayse]);
        Assert.Equal(10m, balances[Burak]);
        Assert.Equal(-70m, balances[Can]);
        Assert.Equal(-270m, balances[Deniz]);
        Assert.Equal(0m, balances.Values.Sum());
    }

    [Fact]
    public async Task DemoHouse_SimplifiedTransfers()
    {
        var transfers = await new BalanceService(_db.CreateUnitOfWork(), new DebtSimplifier()).GetSimplifiedTransfersAsync(Ayse);

        Assert.Equal(3, transfers.Count);
        Assert.Contains(new Transfer(Deniz, Ayse, 270m), transfers);
        Assert.Contains(new Transfer(Can, Ayse, 60m), transfers);
        Assert.Contains(new Transfer(Can, Burak, 10m), transfers);
    }

    [Fact]
    public async Task HarmonyScore_November_UsesDebtsAndTasks()
    {
        var service = new HarmonyScoreService(_db.CreateUnitOfWork(), new HarmonyScoreCalculator());

        var results = await service.CalculateMonthAsync(Ayse, 2026, 11);

        // Deniz: 270 TL eski borç / 470 TL aylık pay → ödeme 0,426; görevini zamanında yaptı; alışveriş yok.
        var deniz = results.Single(r => r.UserId == Deniz);
        Assert.Equal(0.426m, deniz.Components["Ödeme"]);
        Assert.Equal(1m, deniz.Components["Görev"]);
        Assert.Equal(77.04m, deniz.Total);

        // Can: mutfak temizliğini geç yaptı → görev 0,5
        Assert.Equal(0.5m, results.Single(r => r.UserId == Can).Components["Görev"]);

        // Ayşe'nin borcu yok, görevini zamanında yaptı → 100
        Assert.Equal(100m, results.Single(r => r.UserId == Ayse).Total);
    }

    [Fact]
    public async Task HarmonyScore_RecalculatingSameMonth_UpdatesInsteadOfDuplicating()
    {
        await new HarmonyScoreService(_db.CreateUnitOfWork(), new HarmonyScoreCalculator()).CalculateMonthAsync(Ayse, 2026, 11);
        await new HarmonyScoreService(_db.CreateUnitOfWork(), new HarmonyScoreCalculator()).CalculateMonthAsync(Ayse, 2026, 11);

        var history = await new HarmonyScoreService(_db.CreateUnitOfWork(), new HarmonyScoreCalculator()).GetScoreHistoryAsync(Can);
        Assert.Equal(4, history.Count);
    }

    public void Dispose() => _db.Dispose();
}
