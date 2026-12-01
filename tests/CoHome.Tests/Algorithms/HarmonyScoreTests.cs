using CoHome.Business.Scoring;

namespace CoHome.Tests.Algorithms;

public class HarmonyScoreTests
{
    [Fact]
    public void PaymentScore_NoOldDebt_IsOne()
    {
        Assert.Equal(1m, new PaymentScore().Calculate(new ScoreContext { OldDebt = 0, MonthlyShare = 500 }));
    }

    [Fact]
    public void PaymentScore_DebtHalfOfShare_IsHalf()
    {
        Assert.Equal(0.5m, new PaymentScore().Calculate(new ScoreContext { OldDebt = 250, MonthlyShare = 500 }));
    }

    [Fact]
    public void PaymentScore_DebtLargerThanShare_IsZero()
    {
        Assert.Equal(0m, new PaymentScore().Calculate(new ScoreContext { OldDebt = 900, MonthlyShare = 500 }));
    }

    [Fact]
    public void TaskScore_LateTasksCountHalf()
    {
        var context = new ScoreContext { AssignedPoints = 10, OnTimePoints = 6, LatePoints = 4 };

        Assert.Equal(0.8m, new TaskScore().Calculate(context));
    }

    [Fact]
    public void TaskScore_NoTasks_IsOne()
    {
        Assert.Equal(1m, new TaskScore().Calculate(new ScoreContext()));
    }

    [Fact]
    public void StockScore_IsCappedAtOne()
    {
        Assert.Equal(1m, new StockScore().Calculate(new ScoreContext { ItemsBought = 5, FairItemsShare = 2 }));
        Assert.Equal(0.5m, new StockScore().Calculate(new ScoreContext { ItemsBought = 1, FairItemsShare = 2 }));
    }

    [Fact]
    public void Calculator_CombinesWeights_40_40_20()
    {
        var context = new ScoreContext
        {
            OldDebt = 250, MonthlyShare = 500,              // ödeme 0,5
            AssignedPoints = 10, OnTimePoints = 10,          // görev 1
            ItemsBought = 0, FairItemsShare = 2              // stok 0
        };

        var result = new HarmonyScoreCalculator().Calculate(context);

        Assert.Equal(60m, result.Total); // 100 × (0,4×0,5 + 0,4×1 + 0,2×0)
        Assert.Equal(3, result.Components.Count);
    }

    [Fact]
    public void Calculator_WeightsNotSummingToOne_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new HarmonyScoreCalculator(new IScoreComponent[] { new PaymentScore(0.5m), new TaskScore(0.4m) }));
    }

    [Fact]
    public void HouseAverage_IsMeanOfResidents()
    {
        var results = new[]
        {
            new ScoreResult(1, new Dictionary<string, decimal>(), 80m),
            new ScoreResult(2, new Dictionary<string, decimal>(), 60m)
        };

        Assert.Equal(70m, HarmonyScoreCalculator.HouseAverage(results));
    }
}
