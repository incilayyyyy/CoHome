using CoHome.Business.Models;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoHome.Business.Services;

/// <summary>
/// Ana sayfa: giriş yapan kişinin bakiyesi, yaklaşan görevleri, azalan stok ve son duyurular.
/// Ekran tek çağrıyla tüm kartları doldurabilsin diye veriler burada toplanır.
/// </summary>
public class DashboardService : ServiceBase
{
    private const int UpcomingDays = 7;
    private const int RecentPostCount = 5;

    /// <summary>Grafiklerde gösterilen ay sayısı (bu ay dahil).</summary>
    public const int ChartMonths = 6;

    private readonly BalanceService _balanceService;
    private readonly Func<DateTime> _now;

    public DashboardService(IUnitOfWork unitOfWork, BalanceService balanceService, Func<DateTime>? now = null)
        : base(unitOfWork)
    {
        _balanceService = balanceService;
        _now = now ?? (() => DateTime.Now);
    }

    public async Task<DashboardSummary> GetSummaryAsync(int actorUserId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var houseId = actor.HouseId;
        var today = _now().Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var house = await UnitOfWork.Repository<House>().GetByIdAsync(houseId);
        var names = await UnitOfWork.Repository<User>().Query()
            .Where(u => u.HouseId == houseId)
            .ToDictionaryAsync(u => u.Id, u => u.FullName);

        // Bakiye ve sadeleştirilmiş ödemeler
        var balances = await _balanceService.GetBalancesAsync(actorUserId);
        var transfers = await _balanceService.GetSimplifiedTransfersAsync(actorUserId);
        var myTransfers = transfers
            .Where(t => t.FromUserId == actor.Id || t.ToUserId == actor.Id)
            .Select(t => new NamedTransfer(t.FromUserId, NameOf(names, t.FromUserId), t.ToUserId, NameOf(names, t.ToUserId), t.Amount))
            .ToList();

        // Bu ayın harcamaları (SQLite decimal toplayamadığı için toplama bellekte yapılır)
        var monthExpenses = await UnitOfWork.Repository<Expense>().Query()
            .Include(e => e.Shares)
            .Where(e => e.HouseId == houseId && e.Date >= monthStart && e.Date < monthStart.AddMonths(1))
            .ToListAsync();

        // Grafikler: son aylar ve kategoriler
        var chartStart = monthStart.AddMonths(-(ChartMonths - 1));
        var chartExpenses = await UnitOfWork.Repository<Expense>().Query()
            .Include(e => e.Category)
            .Where(e => e.HouseId == houseId && e.Date >= chartStart && e.Date < monthStart.AddMonths(1))
            .ToListAsync();
        var monthlySpending = Enumerable.Range(0, ChartMonths)
            .Select(i => chartStart.AddMonths(i))
            .Select(m => new MonthAmount(m.Year, m.Month, DisplayText.ShortMonthName(m.Month),
                chartExpenses.Where(e => e.Date.Year == m.Year && e.Date.Month == m.Month).Sum(e => e.TotalAmount)))
            .ToList();
        var categorySpending = chartExpenses
            .GroupBy(e => e.Category?.Name ?? "Diğer")
            .Select(g => new CategoryAmount(g.Key, g.Sum(e => e.TotalAmount)))
            .OrderByDescending(c => c.Amount)
            .ToList();

        // Görevlerim
        var openTasks = await UnitOfWork.Repository<TaskAssignment>().Query()
            .Include(a => a.TaskTemplate)
            .Where(a => a.AssignedUserId == actor.Id && a.Status == AssignmentStatus.Planned
                        && a.DueDate <= today.AddDays(UpcomingDays))
            .OrderBy(a => a.DueDate)
            .ToListAsync();

        // Stok ve alışveriş
        var lowStock = (await UnitOfWork.Repository<InventoryItem>().FindAsync(i => i.HouseId == houseId))
            .Where(i => i.IsLow)
            .Select(i => i.Name)
            .OrderBy(n => n)
            .ToList();
        var openShopping = await UnitOfWork.Repository<ShoppingItem>().Query()
            .CountAsync(s => s.HouseId == houseId && s.Status == ShoppingStatus.Requested);

        // Duyuru, arıza, şikayet
        var openPosts = await UnitOfWork.Repository<Post>().Query()
            .CountAsync(p => p.HouseId == houseId && p.Status != PostStatus.Resolved);
        var recentPosts = (await UnitOfWork.Repository<Post>().Query()
                .Where(p => p.HouseId == houseId)
                .OrderByDescending(p => p.CreatedAt)
                .Take(RecentPostCount)
                .ToListAsync())
            .Select(p => new RecentPost(p.Id, p.DisplayType, p.Title, NameOf(names, p.AuthorUserId), p.CreatedAt, DisplayText.Of(p.Status)))
            .ToList();

        // Son skor
        var lastScore = await UnitOfWork.Repository<HarmonyScore>().Query()
            .Where(s => s.UserId == actor.Id)
            .OrderByDescending(s => s.Year).ThenByDescending(s => s.Month)
            .FirstOrDefaultAsync();

        var houseScores = await UnitOfWork.Repository<HarmonyScore>().Query()
            .Where(sc => names.Keys.Contains(sc.UserId))
            .ToListAsync();
        var latestPeriod = houseScores.Select(sc => sc.Year * 100 + sc.Month).DefaultIfEmpty().Max();
        var latestHouseScores = houseScores
            .Where(sc => sc.Year * 100 + sc.Month == latestPeriod)
            .Select(sc => new ResidentScore(sc.UserId, NameOf(names, sc.UserId), sc.TotalScore))
            .OrderByDescending(sc => sc.Score)
            .ToList();

        var pendingReceipts = await UnitOfWork.Repository<Receipt>().Query()
            .CountAsync(r => r.HouseId == houseId && r.Status == ReceiptStatus.Pending);
        var paymentsToConfirm = await UnitOfWork.Repository<Payment>().Query()
            .CountAsync(p => p.ToUserId == actor.Id && !p.IsConfirmed);

        return new DashboardSummary
        {
            HouseName = house?.Name ?? string.Empty,
            Currency = house?.Currency ?? "TRY",
            UserFullName = actor.FullName,
            IsAdmin = actor.IsAdmin,
            MyBalance = balances.GetValueOrDefault(actor.Id),
            MyTransfers = myTransfers,
            HouseSpentThisMonth = monthExpenses.Sum(e => e.TotalAmount),
            MySpentShareThisMonth = monthExpenses.SelectMany(e => e.Shares).Where(s => s.UserId == actor.Id).Sum(s => s.ShareAmount),
            MyUpcomingTasks = openTasks
                .Select(a => new UpcomingTask(a.Id, a.TaskTemplate!.Name, a.DueDate, a.DueDate.Date < today))
                .ToList(),
            MyOverdueTaskCount = openTasks.Count(a => a.DueDate.Date < today),
            LowStockItems = lowStock,
            OpenShoppingItemCount = openShopping,
            OpenPostCount = openPosts,
            RecentPosts = recentPosts,
            MyLastScore = lastScore?.TotalScore,
            LastScorePeriod = lastScore is null ? null : DisplayText.MonthName(lastScore.Year, lastScore.Month),
            PendingReceiptCount = pendingReceipts,
            PaymentsAwaitingMyConfirmation = paymentsToConfirm,
            MonthlySpending = monthlySpending,
            CategorySpending = categorySpending,
            LatestHouseScores = latestHouseScores
        };
    }

    private static string NameOf(IReadOnlyDictionary<int, string> names, int userId) =>
        names.TryGetValue(userId, out var name) ? name : $"#{userId}";
}
