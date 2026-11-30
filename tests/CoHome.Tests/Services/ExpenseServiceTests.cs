using CoHome.Business.Models;
using CoHome.Business.Services;
using CoHome.Business.Splitting;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using CoHome.Tests.TestInfrastructure;

namespace CoHome.Tests.Services;

public class ExpenseServiceTests : IDisposable
{
    private static readonly DateTime Today = new(2026, 12, 1);
    private const int MarketCategory = 1;

    private readonly TestDatabase _db = new();

    private ExpenseService CreateService() => new(_db.CreateUnitOfWork(), new SplitStrategyFactory(), () => Today);

    [Fact]
    public async Task CreateEqualExpense_SavesSharesThatAddUp()
    {
        var expense = await CreateService().CreateExpenseAsync(TestDatabase.Burak, new CreateExpenseRequest
        {
            PaidByUserId = TestDatabase.Burak,
            CategoryId = MarketCategory,
            Title = "Pazar alışverişi",
            Date = Today,
            SplitMethod = SplitMethod.Equal,
            TotalAmount = 250m,
            ParticipantIds = [TestDatabase.Ayse, TestDatabase.Burak, TestDatabase.Can]
        });

        var saved = await CreateService().GetExpenseDetailAsync(TestDatabase.Can, expense.Id);
        Assert.Equal(3, saved.Shares.Count);
        Assert.Equal(250m, saved.Shares.Sum(s => s.ShareAmount));
        Assert.Equal(83.34m, saved.Shares.Single(s => s.UserId == TestDatabase.Ayse).ShareAmount);
    }

    [Fact]
    public async Task CreateItemizedExpense_TotalComesFromItems()
    {
        var expense = await CreateService().CreateExpenseAsync(TestDatabase.Can, new CreateExpenseRequest
        {
            PaidByUserId = TestDatabase.Can,
            CategoryId = MarketCategory,
            Title = "Market fişi",
            Date = Today,
            SplitMethod = SplitMethod.Itemized,
            ParticipantIds = [1, 2, 3, 4],
            Items =
            [
                new ExpenseItemInput { Name = "Ekmek", Quantity = 4, UnitPrice = 15m },
                new ExpenseItemInput { Name = "Enerji içeceği", Quantity = 2, UnitPrice = 40m, IsShared = false, OwnerUserId = TestDatabase.Can }
            ]
        });

        var saved = await CreateService().GetExpenseDetailAsync(TestDatabase.Can, expense.Id);
        Assert.Equal(140m, saved.TotalAmount);
        Assert.Equal(2, saved.Items.Count);
        Assert.Equal(95m, saved.Shares.Single(s => s.UserId == TestDatabase.Can).ShareAmount);
    }

    [Fact]
    public async Task Resident_CannotRecordExpensePaidBySomeoneElse()
    {
        await Assert.ThrowsAsync<AuthorizationException>(() => CreateService().CreateExpenseAsync(TestDatabase.Burak,
            new CreateExpenseRequest
            {
                PaidByUserId = TestDatabase.Can,
                CategoryId = MarketCategory,
                Title = "Market",
                Date = Today,
                TotalAmount = 100m,
                ParticipantIds = [2, 3]
            }));
    }

    [Fact]
    public async Task FutureDate_Throws()
    {
        await Assert.ThrowsAsync<ValidationException>(() => CreateService().CreateExpenseAsync(TestDatabase.Ayse,
            new CreateExpenseRequest
            {
                PaidByUserId = TestDatabase.Ayse,
                CategoryId = MarketCategory,
                Title = "Market",
                Date = Today.AddDays(3),
                TotalAmount = 100m,
                ParticipantIds = [1, 2]
            }));
    }

    [Fact]
    public async Task ParticipantFromAnotherHouse_Throws()
    {
        await Assert.ThrowsAsync<ValidationException>(() => CreateService().CreateExpenseAsync(TestDatabase.Ayse,
            new CreateExpenseRequest
            {
                PaidByUserId = TestDatabase.Ayse,
                CategoryId = MarketCategory,
                Title = "Market",
                Date = Today,
                TotalAmount = 100m,
                ParticipantIds = [1, 999]
            }));
    }

    [Fact]
    public async Task Resident_CannotDeleteOthersExpense()
    {
        // 1 numaralı gideri (elektrik faturası) Ayşe ödedi.
        await Assert.ThrowsAsync<AuthorizationException>(() => CreateService().DeleteExpenseAsync(TestDatabase.Burak, 1));
    }

    [Fact]
    public async Task Admin_DeletesExpense_WithItemsAndShares()
    {
        await CreateService().DeleteExpenseAsync(TestDatabase.Ayse, 4);

        using var context = _db.CreateContext();
        Assert.False(context.Expenses.Any(e => e.Id == 4));
        Assert.False(context.ExpenseItems.Any(i => i.ExpenseId == 4));
        Assert.False(context.ExpenseShares.Any(s => s.ExpenseId == 4));
    }

    [Fact]
    public async Task GetExpenses_FiltersByDate()
    {
        var expenses = await CreateService().GetExpensesAsync(TestDatabase.Deniz, new DateTime(2026, 11, 15), new DateTime(2026, 11, 30));

        Assert.Equal(2, expenses.Count);
    }

    [Fact]
    public async Task AddCategory_DuplicateName_Throws()
    {
        await Assert.ThrowsAsync<ValidationException>(() => CreateService().AddCategoryAsync(TestDatabase.Ayse, "Market", true));
    }

    public void Dispose() => _db.Dispose();
}
