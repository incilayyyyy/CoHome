using CoHome.Entities;

namespace CoHome.Tests.Entities;

public class ExpenseTests
{
    [Fact]
    public void AddItem_RecalculatesTotalFromItems()
    {
        var expense = new Expense { Title = "Market" };

        expense.AddItem(new ExpenseItem("Deterjan", 2, 65m));
        expense.AddItem(new ExpenseItem("Çikolata", 3, 20m));

        Assert.Equal(190m, expense.TotalAmount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public void SetTotalAmount_RejectsZeroOrNegative(decimal amount)
    {
        var expense = new Expense();

        Assert.Throws<ArgumentOutOfRangeException>(() => expense.SetTotalAmount(amount));
    }

    [Fact]
    public void AddShare_SameUserTwice_Throws()
    {
        var expense = new Expense();
        expense.SetTotalAmount(100m);
        expense.AddShare(new ExpenseShare { UserId = 1, ShareAmount = 50m });

        Assert.Throws<InvalidOperationException>(() =>
            expense.AddShare(new ExpenseShare { UserId = 1, ShareAmount = 50m }));
    }

    [Fact]
    public void SharesAreBalanced_TrueWhenSharesMatchTotal()
    {
        var expense = new Expense();
        expense.SetTotalAmount(100m);
        expense.AddShare(new ExpenseShare { UserId = 1, ShareAmount = 33.33m });
        expense.AddShare(new ExpenseShare { UserId = 2, ShareAmount = 33.33m });
        expense.AddShare(new ExpenseShare { UserId = 3, ShareAmount = 33.34m });

        Assert.True(expense.SharesAreBalanced());
    }
}
