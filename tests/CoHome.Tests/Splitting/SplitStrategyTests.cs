using CoHome.Business.Splitting;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;

namespace CoHome.Tests.Splitting;

public class SplitStrategyTests
{
    [Fact]
    public void EqualSplit_DividesEvenly()
    {
        var shares = new EqualSplit().Calculate(new SplitRequest { TotalAmount = 800m, ParticipantIds = [1, 2, 3, 4] });

        Assert.All(shares.Values, v => Assert.Equal(200m, v));
    }

    [Fact]
    public void EqualSplit_LeftoverCentsGoToFirstPeople_AndTotalStaysExact()
    {
        var shares = new EqualSplit().Calculate(new SplitRequest { TotalAmount = 100m, ParticipantIds = [1, 2, 3] });

        Assert.Equal(33.34m, shares[1]);
        Assert.Equal(33.33m, shares[2]);
        Assert.Equal(33.33m, shares[3]);
        Assert.Equal(100m, shares.Values.Sum());
    }

    [Fact]
    public void EqualSplit_NoParticipants_Throws()
    {
        Assert.Throws<ValidationException>(() =>
            new EqualSplit().Calculate(new SplitRequest { TotalAmount = 100m }));
    }

    [Fact]
    public void PercentageSplit_UsesGivenPercentages()
    {
        var shares = new PercentageSplit().Calculate(new SplitRequest
        {
            TotalAmount = 1000m,
            Percentages = new Dictionary<int, decimal> { [1] = 40, [2] = 30, [3] = 30 }
        });

        Assert.Equal(400m, shares[1]);
        Assert.Equal(300m, shares[2]);
        Assert.Equal(300m, shares[3]);
    }

    [Fact]
    public void PercentageSplit_RoundingDifference_IsAbsorbed()
    {
        var shares = new PercentageSplit().Calculate(new SplitRequest
        {
            TotalAmount = 100m,
            Percentages = new Dictionary<int, decimal> { [1] = 33.33m, [2] = 33.33m, [3] = 33.34m }
        });

        Assert.Equal(100m, shares.Values.Sum());
    }

    [Theory]
    [InlineData(50, 30)]
    [InlineData(60, 50)]
    public void PercentageSplit_TotalNot100_Throws(decimal first, decimal second)
    {
        Assert.Throws<ValidationException>(() => new PercentageSplit().Calculate(new SplitRequest
        {
            TotalAmount = 100m,
            Percentages = new Dictionary<int, decimal> { [1] = first, [2] = second }
        }));
    }

    [Fact]
    public void ItemizedSplit_SharedItemsDividedPersonalItemsToOwner()
    {
        // Demo evdeki "Temizlik malzemeleri" gideri: 200 TL ortak, 60 TL Ayşe'nin çikolatası.
        var items = new List<ExpenseItem>
        {
            new("Bulaşık deterjanı", 2, 65m),
            new("Çamaşır suyu", 2, 35m),
            new("Çikolata", 3, 20m) { IsShared = false, OwnerUserId = 1 }
        };

        var shares = new ItemizedSplit().Calculate(new SplitRequest { ParticipantIds = [1, 2, 3, 4], Items = items });

        Assert.Equal(110m, shares[1]);
        Assert.Equal(50m, shares[2]);
        Assert.Equal(50m, shares[3]);
        Assert.Equal(50m, shares[4]);
        Assert.Equal(260m, shares.Values.Sum());
    }

    [Fact]
    public void ItemizedSplit_PersonalItemWithoutOwner_Throws()
    {
        var items = new List<ExpenseItem> { new("Çikolata", 1, 20m) { IsShared = false } };

        Assert.Throws<ValidationException>(() =>
            new ItemizedSplit().Calculate(new SplitRequest { ParticipantIds = [1, 2], Items = items }));
    }

    [Theory]
    [InlineData(SplitMethod.Equal, typeof(EqualSplit))]
    [InlineData(SplitMethod.Percentage, typeof(PercentageSplit))]
    [InlineData(SplitMethod.Itemized, typeof(ItemizedSplit))]
    public void Factory_ReturnsMatchingStrategy(SplitMethod method, Type expectedType)
    {
        Assert.IsType(expectedType, new SplitStrategyFactory().Get(method));
    }
}
