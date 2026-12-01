using CoHome.AI.Clients;
using CoHome.AI.Mediation;
using CoHome.AI.Receipts;
using CoHome.Business.Models;
using CoHome.Business.Services;
using CoHome.Business.Splitting;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using CoHome.Tests.TestInfrastructure;
using Microsoft.EntityFrameworkCore;
using static CoHome.Tests.TestInfrastructure.TestDatabase;

namespace CoHome.Tests.Services;

public class ReceiptAndMediationServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 6, 15, 0, 0);
    private readonly TestDatabase _db = new();
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "cohome-tests-" + Guid.NewGuid().ToString("N"));

    private ReceiptService Receipts()
    {
        var unitOfWork = _db.CreateUnitOfWork();
        var expenses = new ExpenseService(unitOfWork, new SplitStrategyFactory(), () => Now);
        return new ReceiptService(unitOfWork, expenses, new ReceiptReader(new FakeAiClient()), _folder, () => Now);
    }

    private MediationService Mediation() => new(_db.CreateUnitOfWork(), new AiMediator(new FakeAiClient()), () => Now);

    [Fact]
    public async Task ReadThenConfirm_CreatesItemizedExpenseAndUpdatesStock()
    {
        var (receipt, result) = await Receipts().ReadAsync(Can, [0xFF, 0xD8, 0xFF], "image/jpeg");

        Assert.True(File.Exists(receipt.ImagePath));
        Assert.Equal(ReceiptStatus.Pending, receipt.Status);
        Assert.Equal(312.50m, receipt.DetectedTotal);

        var request = new ConfirmReceiptRequest
        {
            Title = "Market fişi",
            CategoryId = 1,
            Date = Now.Date,
            ParticipantIds = [Ayse, Burak, Can, Deniz],
            Items = result.Items.Select(i => new ExpenseItemInput
            {
                Name = i.Name, Quantity = i.Quantity, UnitPrice = i.UnitPrice,
                IsShared = i.IsShared, OwnerUserId = i.IsShared ? null : Can
            }).ToList(),
            InventoryIncrements = new Dictionary<int, decimal> { [1] = 12 } // 12 rulo tuvalet kağıdı
        };

        var expense = await Receipts().ConfirmAsync(Can, receipt.Id, request);

        using var context = _db.CreateContext();
        var saved = await context.Expenses.Include(e => e.Shares).SingleAsync(e => e.Id == expense.Id);
        Assert.Equal(receipt.Id, saved.ReceiptId);
        Assert.Equal(SplitMethod.Itemized, saved.SplitMethod);
        Assert.Equal(312.50m, saved.Shares.Sum(s => s.ShareAmount));
        Assert.Equal(ReceiptStatus.Confirmed, (await context.Receipts.FindAsync(receipt.Id))!.Status);
        Assert.Equal(18m, (await context.InventoryItems.FindAsync(1))!.Quantity);

        var shopping = (await context.ShoppingItems.FindAsync(1))!;
        Assert.Equal(ShoppingStatus.Bought, shopping.Status);
        Assert.Equal(expense.Id, shopping.ExpenseId);
    }

    [Fact]
    public async Task ConfirmTwice_Throws()
    {
        var (receipt, result) = await Receipts().ReadAsync(Can, [1], "image/jpeg");
        var request = new ConfirmReceiptRequest
        {
            CategoryId = 1, Date = Now.Date, ParticipantIds = [Can],
            Items = [new ExpenseItemInput { Name = "Su", Quantity = 1, UnitPrice = 10 }]
        };
        await Receipts().ConfirmAsync(Can, receipt.Id, request);

        await Assert.ThrowsAsync<ValidationException>(() => Receipts().ConfirmAsync(Can, receipt.Id, request));
    }

    [Fact]
    public async Task AskMediator_SavesResult_AdminAppliesAssignments()
    {
        var (result, outcome) = await Mediation().AskAsync(Deniz, 3);

        Assert.NotEmpty(outcome.Summary);
        Assert.Equal("Demo/demo-mode", result.ModelName);

        var applied = await Mediation().ApplyAsync(Ayse, result.Id);

        Assert.Equal(2, applied);
        using var context = _db.CreateContext();
        var mediatorAssignments = context.TaskAssignments.Where(a => a.Source == AssignmentSource.Mediator).ToList();
        Assert.Equal(2, mediatorAssignments.Count);
        Assert.All(mediatorAssignments, a => Assert.Equal(Can, a.AssignedUserId));
        Assert.Equal(PostStatus.InProgress, (await context.Posts.FindAsync(3))!.Status);
    }

    [Fact]
    public async Task Resident_CannotApplyMediation()
    {
        var (result, _) = await Mediation().AskAsync(Deniz, 3);

        await Assert.ThrowsAsync<AuthorizationException>(() => Mediation().ApplyAsync(Deniz, result.Id));
    }

    [Fact]
    public async Task ApplyTwice_Throws()
    {
        var (result, _) = await Mediation().AskAsync(Deniz, 3);
        await Mediation().ApplyAsync(Ayse, result.Id);

        await Assert.ThrowsAsync<ValidationException>(() => Mediation().ApplyAsync(Ayse, result.Id));
    }

    public void Dispose()
    {
        _db.Dispose();
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }
}
