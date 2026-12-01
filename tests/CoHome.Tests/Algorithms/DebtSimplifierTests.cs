using CoHome.Business.Balances;

namespace CoHome.Tests.Algorithms;

public class DebtSimplifierTests
{
    private readonly DebtSimplifier _simplifier = new();

    [Fact]
    public void DesignDocumentExample_ProducesThreeTransfersToAyse()
    {
        // Ayşe +300, Burak −100, Can −150, Deniz −50
        var balances = new Dictionary<int, decimal> { [1] = 300m, [2] = -100m, [3] = -150m, [4] = -50m };

        var transfers = _simplifier.Simplify(balances);

        Assert.Equal(3, transfers.Count);
        Assert.Contains(new Transfer(3, 1, 150m), transfers);
        Assert.Contains(new Transfer(2, 1, 100m), transfers);
        Assert.Contains(new Transfer(4, 1, 50m), transfers);
        Assert.Equal(new Transfer(3, 1, 150m), transfers[0]); // en büyük borç önce
    }

    [Fact]
    public void TransfersSettleEveryone_AndAreAtMostNMinusOne()
    {
        var balances = new Dictionary<int, decimal>
        {
            [1] = 120.50m, [2] = 80m, [3] = -45.25m, [4] = -60m, [5] = -95.25m
        };

        var transfers = _simplifier.Simplify(balances);

        Assert.True(transfers.Count <= balances.Count - 1);
        var after = new Dictionary<int, decimal>(balances);
        foreach (var t in transfers)
        {
            Assert.True(t.Amount > 0);
            after[t.FromUserId] += t.Amount;
            after[t.ToUserId] -= t.Amount;
        }
        Assert.All(after.Values, v => Assert.Equal(0m, v));
    }

    [Fact]
    public void AllSettled_ReturnsNoTransfers()
    {
        Assert.Empty(_simplifier.Simplify(new Dictionary<int, decimal> { [1] = 0m, [2] = 0m }));
    }

    [Fact]
    public void CentRoundingNoise_IsIgnored()
    {
        var transfers = _simplifier.Simplify(new Dictionary<int, decimal> { [1] = 0.004m, [2] = -0.004m });

        Assert.Empty(transfers);
    }

    [Fact]
    public void BalancesNotSummingToZero_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            _simplifier.Simplify(new Dictionary<int, decimal> { [1] = 100m, [2] = -50m }));
    }
}
