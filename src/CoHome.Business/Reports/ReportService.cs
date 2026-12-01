using CoHome.AI.Core;
using CoHome.AI.Reports;
using CoHome.Business.Balances;
using CoHome.Business.Models;
using CoHome.Business.Scoring;
using CoHome.Business.Services;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CoHome.Business.Reports;

/// <summary>
/// Aylık rapor verisini toplar: giderler, kategori dağılımı, kişi bazında ödeme/pay/bakiye,
/// görev performansı, Ev Uyum Skorları, borç sadeleştirme önerisi ve isteğe bağlı yapay zeka yorumu.
/// </summary>
public class ReportService : ServiceBase
{
    private readonly BalanceService _balanceService;
    private readonly HarmonyScoreService _scoreService;
    private readonly IReportSummarizer? _summarizer;
    private readonly DebtSimplifier _debtSimplifier = new();
    private readonly Func<DateTime> _now;

    public ReportService(IUnitOfWork unitOfWork, BalanceService balanceService, HarmonyScoreService scoreService,
        IReportSummarizer? summarizer = null, Func<DateTime>? now = null) : base(unitOfWork)
    {
        _balanceService = balanceService;
        _scoreService = scoreService;
        _summarizer = summarizer;
        _now = now ?? (() => DateTime.Now);
    }

    /// <param name="includeAiSummary">true ise rapora yapay zeka yorumu eklenir; hata olursa rapor yorumsuz döner.</param>
    public async Task<MonthlyReport> BuildMonthlyReportAsync(int actorUserId, int year, int month,
        bool includeAiSummary = true, CancellationToken cancellationToken = default)
    {
        if (month is < 1 or > 12)
            throw new ValidationException("Ay 1 ile 12 arasında olmalıdır.", nameof(month));

        var monthStart = new DateTime(year, month, 1);
        if (monthStart > _now().Date)
            throw new ValidationException("Henüz başlamamış bir ay için rapor oluşturulamaz.", nameof(month));

        var actor = await GetActiveUserAsync(actorUserId);
        var houseId = actor.HouseId;
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var nextMonthStart = monthStart.AddMonths(1);

        var house = await UnitOfWork.Repository<House>().GetByIdAsync(houseId)
                    ?? throw new NotFoundException("Ev", houseId);
        var users = await UnitOfWork.Repository<User>().FindAsync(u => u.HouseId == houseId);
        var names = users.ToDictionary(u => u.Id, u => u.FullName);
        string NameOf(int id) => names.TryGetValue(id, out var n) ? n : $"#{id}";

        // Giderler (bu ay ve karşılaştırma için önceki ay)
        var expenses = await UnitOfWork.Repository<Expense>().Query()
            .Include(e => e.Shares)
            .Include(e => e.Category)
            .Where(e => e.HouseId == houseId && e.Date >= monthStart && e.Date < nextMonthStart)
            .OrderBy(e => e.Date).ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);
        var previousMonthTotal = (await UnitOfWork.Repository<Expense>().Query()
                .Where(e => e.HouseId == houseId && e.Date >= monthStart.AddMonths(-1) && e.Date < monthStart)
                .Select(e => e.TotalAmount)
                .ToListAsync(cancellationToken))
            .Sum();

        var totalSpent = expenses.Sum(e => e.TotalAmount);
        var categories = expenses
            .GroupBy(e => e.Category?.Name ?? "Diğer")
            .Select(g => new CategoryTotal(g.Key, g.Sum(e => e.TotalAmount),
                totalSpent == 0 ? 0 : Math.Round(g.Sum(e => e.TotalAmount) * 100m / totalSpent, 1)))
            .OrderByDescending(c => c.Amount)
            .ToList();

        // Ay sonundaki bakiyeler ve o güne göre sadeleştirilmiş borçlar
        var balances = await _balanceService.CalculateHouseBalancesAsync(houseId, monthEnd.AddDays(1).AddTicks(-1));
        var transfers = _debtSimplifier.Simplify(balances)
            .Select(t => new ReportTransferLine(NameOf(t.FromUserId), NameOf(t.ToUserId), t.Amount))
            .ToList();

        // Görevler
        var assignments = await UnitOfWork.Repository<TaskAssignment>().Query()
            .Include(a => a.TaskTemplate)
            .Where(a => a.TaskTemplate!.HouseId == houseId && a.DueDate >= monthStart && a.DueDate < nextMonthStart)
            .OrderBy(a => a.DueDate).ThenBy(a => a.Id)
            .ToListAsync(cancellationToken);
        var today = _now().Date;
        bool IsMissed(TaskAssignment a) => a.Status == AssignmentStatus.Planned && a.DueDate.Date < today;

        // Skorlar: ay bittiyse ya da devam ediyorsa güncel hâliyle hesaplanıp kaydedilir.
        var scores = (await _scoreService.CalculateMonthAsync(actorUserId, year, month))
            .ToDictionary(s => s.UserId, s => s.Total);

        // Rapora, ay içinde hareketi olan pasif sakinler de girer.
        var residentIds = users
            .Where(u => u.IsActive || balances.ContainsKey(u.Id) || expenses.Any(e => e.PaidByUserId == u.Id))
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .ToList();

        var residents = residentIds.Select(id =>
        {
            var own = assignments.Where(a => a.AssignedUserId == id && a.Status != AssignmentStatus.Skipped).ToList();
            return new ReportResidentLine(
                id,
                NameOf(id),
                Paid: expenses.Where(e => e.PaidByUserId == id).Sum(e => e.TotalAmount),
                Share: expenses.SelectMany(e => e.Shares).Where(s => s.UserId == id).Sum(s => s.ShareAmount),
                BalanceAtMonthEnd: balances.GetValueOrDefault(id),
                TasksAssigned: own.Count,
                TasksOnTime: own.Count(a => a.Status == AssignmentStatus.Done),
                TasksLate: own.Count(a => a.Status == AssignmentStatus.Late),
                TasksMissed: own.Count(IsMissed),
                HarmonyScore: scores.TryGetValue(id, out var score) ? score : null);
        }).ToList();

        var lowStock = (await UnitOfWork.Repository<InventoryItem>().FindAsync(i => i.HouseId == houseId))
            .Where(i => i.IsLow)
            .Select(i => $"{i.Name} ({i.Quantity:0.##}/{i.MinQuantity:0.##} {i.Unit})")
            .ToList();

        var report = new MonthlyReport
        {
            HouseId = houseId,
            HouseName = house.Name,
            HouseAddress = house.Address,
            Currency = house.Currency,
            Year = year,
            Month = month,
            PeriodName = DisplayText.MonthName(year, month),
            GeneratedAt = _now(),
            GeneratedBy = actor.FullName,
            TotalSpent = totalSpent,
            PreviousMonthTotal = previousMonthTotal,
            ExpenseCount = expenses.Count,
            Categories = categories,
            Expenses = expenses.Select(e => new ReportExpenseLine(e.Date, e.Title, e.Category?.Name ?? "Diğer",
                NameOf(e.PaidByUserId), e.TotalAmount, DisplayText.Of(e.SplitMethod))).ToList(),
            Residents = residents,
            Transfers = transfers,
            Tasks = assignments.Select(a => new ReportTaskLine(a.DueDate, a.TaskTemplate!.Name, NameOf(a.AssignedUserId),
                IsMissed(a) ? "Yapılmadı" : DisplayText.Of(a.Status))).ToList(),
            LowStockItems = lowStock,
            HouseAverageScore = scores.Count == 0 ? null : Math.Round(scores.Values.Average(), 1)
        };

        if (includeAiSummary && _summarizer is not null)
            await AddAiSummaryAsync(report, cancellationToken);

        return report;
    }

    private async Task AddAiSummaryAsync(MonthlyReport report, CancellationToken cancellationToken)
    {
        var input = new ReportSummaryInput
        {
            PeriodName = report.PeriodName,
            Currency = report.Currency,
            TotalSpent = report.TotalSpent,
            PreviousMonthTotal = report.PreviousMonthTotal > 0 ? report.PreviousMonthTotal : null,
            CategoryTotals = report.Categories.ToDictionary(c => c.Category, c => c.Amount),
            Residents = report.Residents.Select(r => new ResidentMonthStats(r.UserId, r.FullName, r.Paid, r.Share,
                r.BalanceAtMonthEnd, r.TasksAssigned, r.TasksOnTime, r.TasksLate, r.TasksMissed, r.HarmonyScore)).ToList(),
            LowStockItems = report.LowStockItems
        };

        try
        {
            var summary = await _summarizer!.SummarizeAsync(input, cancellationToken);
            report.AiSummary = summary.Summary;
            report.AiAdvice = summary.Advice;
            report.AiModelName = summary.ModelName;
        }
        catch (AiServiceException ex)
        {
            // Yapay zeka yorumu raporun olmazsa olmazı değil; rapor yorumsuz da üretilebilir.
            report.AiError = ex.Message;
        }
    }
}
