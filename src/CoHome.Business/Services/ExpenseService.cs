using CoHome.Business.Models;
using CoHome.Business.Splitting;
using CoHome.Business.Validation;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CoHome.Business.Services;

/// <summary>
/// Gider ekleme, listeleme, silme ve gider kategorileri.
/// </summary>
public class ExpenseService : ServiceBase
{
    private readonly SplitStrategyFactory _splitStrategies;
    private readonly Func<DateTime> _now;

    public ExpenseService(IUnitOfWork unitOfWork, SplitStrategyFactory splitStrategies, Func<DateTime>? now = null)
        : base(unitOfWork)
    {
        _splitStrategies = splitStrategies;
        _now = now ?? (() => DateTime.Now);
    }

    public async Task<Expense> CreateExpenseAsync(int actorUserId, CreateExpenseRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var actor = await GetActiveUserAsync(actorUserId);

        // 1) Doğrulama
        var title = Guard.NotEmpty(request.Title, nameof(request.Title), "Gider başlığı", 150);

        if (request.Date.Date > _now().Date)
            throw new ValidationException("Gider tarihi ileri bir tarih olamaz.", nameof(request.Date));

        if (!actor.IsAdmin && request.PaidByUserId != actor.Id)
            throw new AuthorizationException("Sakinler yalnızca kendi ödedikleri gideri girebilir.");

        var payer = await GetActiveUserAsync(request.PaidByUserId);
        EnsureSameHouse(actor, payer.HouseId);

        var category = await UnitOfWork.Repository<ExpenseCategory>().GetByIdAsync(request.CategoryId)
                       ?? throw new ValidationException("Gider kategorisi seçilmelidir.", nameof(request.CategoryId));
        EnsureSameHouse(actor, category.HouseId);

        var involvedUserIds = request.ParticipantIds
            .Concat(request.Percentages.Keys)
            .Concat(request.Items.Where(i => i.OwnerUserId.HasValue).Select(i => i.OwnerUserId!.Value))
            .Distinct()
            .ToList();
        await EnsureActiveResidentsAsync(actor.HouseId, involvedUserIds);

        if (request.ReceiptId is int receiptId)
        {
            var receipt = await UnitOfWork.Repository<Receipt>().GetByIdAsync(receiptId)
                          ?? throw new NotFoundException("Fiş", receiptId);
            EnsureSameHouse(actor, receipt.HouseId);
            if (await UnitOfWork.Repository<Expense>().AnyAsync(e => e.ReceiptId == receiptId))
                throw new ValidationException("Bu fişten zaten bir gider oluşturulmuş.");
        }

        // 2) Gideri oluştur
        var expense = new Expense
        {
            HouseId = actor.HouseId,
            PaidByUserId = payer.Id,
            CategoryId = category.Id,
            Title = title,
            Date = request.Date.Date,
            SplitMethod = request.SplitMethod,
            ReceiptId = request.ReceiptId
        };

        if (request.SplitMethod == SplitMethod.Itemized)
        {
            foreach (var input in request.Items)
            {
                var name = Guard.NotEmpty(input.Name, nameof(input.Name), "Kalem adı", 150);
                if (input.Quantity <= 0)
                    throw new ValidationException($"\"{name}\" kaleminin adedi sıfırdan büyük olmalıdır.");
                if (input.UnitPrice < 0)
                    throw new ValidationException($"\"{name}\" kaleminin fiyatı eksi olamaz.");

                expense.AddItem(new ExpenseItem(name, input.Quantity, input.UnitPrice)
                {
                    IsShared = input.IsShared,
                    OwnerUserId = input.IsShared ? null : input.OwnerUserId
                });
            }

            if (expense.TotalAmount <= 0)
                throw new ValidationException("Kalemlerin toplamı sıfırdan büyük olmalıdır.");
        }
        else
        {
            expense.SetTotalAmount(Guard.Positive(request.TotalAmount, nameof(request.TotalAmount), "Gider tutarı"));
        }

        // 3) Payları seçilen stratejiyle hesapla
        var strategy = _splitStrategies.Get(request.SplitMethod);
        var shares = strategy.Calculate(new SplitRequest
        {
            TotalAmount = expense.TotalAmount,
            ParticipantIds = request.ParticipantIds,
            Percentages = request.Percentages,
            Items = expense.Items.ToList()
        });

        foreach (var (userId, amount) in shares.Where(s => s.Value > 0))
            expense.AddShare(new ExpenseShare { UserId = userId, ShareAmount = amount });

        if (!expense.SharesAreBalanced())
            throw new InvalidOperationException("Payların toplamı gider tutarını tutmuyor.");

        UnitOfWork.Repository<Expense>().Add(expense);
        await UnitOfWork.SaveChangesAsync();
        return expense;
    }

    public async Task<List<Expense>> GetExpensesAsync(int actorUserId, DateTime? from = null, DateTime? to = null)
    {
        var actor = await GetActiveUserAsync(actorUserId);

        var query = UnitOfWork.Repository<Expense>().Query()
            .Include(e => e.PaidByUser)
            .Include(e => e.Category)
            .Where(e => e.HouseId == actor.HouseId);

        if (from.HasValue)
            query = query.Where(e => e.Date >= from.Value.Date);
        if (to.HasValue)
            query = query.Where(e => e.Date <= to.Value.Date);

        return await query.OrderByDescending(e => e.Date).ThenByDescending(e => e.Id).ToListAsync();
    }

    /// <summary>Gideri kalemleri ve paylarıyla birlikte getirir.</summary>
    public async Task<Expense> GetExpenseDetailAsync(int actorUserId, int expenseId)
    {
        var actor = await GetActiveUserAsync(actorUserId);

        var expense = await UnitOfWork.Repository<Expense>().Query()
                          .Include(e => e.PaidByUser)
                          .Include(e => e.Category)
                          .Include(e => e.Items).ThenInclude(i => i.OwnerUser)
                          .Include(e => e.Shares).ThenInclude(s => s.User)
                          .FirstOrDefaultAsync(e => e.Id == expenseId)
                      ?? throw new NotFoundException("Gider", expenseId);

        EnsureSameHouse(actor, expense.HouseId);
        return expense;
    }

    /// <summary>Gideri yalnızca ödeyen kişi ya da ev yöneticisi silebilir.</summary>
    public async Task DeleteExpenseAsync(int actorUserId, int expenseId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var expense = await UnitOfWork.Repository<Expense>().GetByIdAsync(expenseId)
                      ?? throw new NotFoundException("Gider", expenseId);

        EnsureSameHouse(actor, expense.HouseId);
        if (!actor.IsAdmin && expense.PaidByUserId != actor.Id)
            throw new AuthorizationException("Bu gideri yalnızca ödeyen kişi ya da ev yöneticisi silebilir.");

        // Alışveriş listesinde bu gidere bağlı satırlar varsa bağlantı kaldırılır.
        var shoppingItems = await UnitOfWork.Repository<ShoppingItem>().FindAsync(s => s.ExpenseId == expenseId);
        foreach (var item in shoppingItems)
            item.ExpenseId = null;

        // Kalemler ve paylar veritabanında Cascade ile birlikte silinir.
        UnitOfWork.Repository<Expense>().Remove(expense);
        await UnitOfWork.SaveChangesAsync();
    }

    // ---------- Kategoriler ----------

    public async Task<List<ExpenseCategory>> GetCategoriesAsync(int actorUserId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        return await UnitOfWork.Repository<ExpenseCategory>().Query()
            .Where(c => c.HouseId == actor.HouseId)
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<ExpenseCategory> AddCategoryAsync(int actorUserId, string name, bool defaultShared)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var categoryName = Guard.NotEmpty(name, nameof(name), "Kategori adı", 50);

        var categories = UnitOfWork.Repository<ExpenseCategory>();
        if (await categories.AnyAsync(c => c.HouseId == admin.HouseId && c.Name == categoryName))
            throw new ValidationException("Bu isimde bir kategori zaten var.", nameof(name));

        var category = new ExpenseCategory { HouseId = admin.HouseId, Name = categoryName, DefaultShared = defaultShared };
        categories.Add(category);
        await UnitOfWork.SaveChangesAsync();
        return category;
    }

    public async Task DeleteCategoryAsync(int actorUserId, int categoryId)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var category = await UnitOfWork.Repository<ExpenseCategory>().GetByIdAsync(categoryId)
                       ?? throw new NotFoundException("Kategori", categoryId);
        EnsureSameHouse(admin, category.HouseId);

        if (await UnitOfWork.Repository<Expense>().AnyAsync(e => e.CategoryId == categoryId))
            throw new ValidationException("Bu kategoride giderler var, silinemez.");

        UnitOfWork.Repository<ExpenseCategory>().Remove(category);
        await UnitOfWork.SaveChangesAsync();
    }

    private async Task EnsureActiveResidentsAsync(int houseId, IReadOnlyCollection<int> userIds)
    {
        if (userIds.Count == 0)
            return;

        var validCount = await UnitOfWork.Repository<User>()
            .CountAsync(u => userIds.Contains(u.Id) && u.HouseId == houseId && u.IsActive);

        if (validCount != userIds.Count)
            throw new ValidationException("Seçilen kişilerden biri bu evin aktif sakini değil.");
    }
}
