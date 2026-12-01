using CoHome.Business.Balances;
using CoHome.Business.Scoring;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CoHome.Business.Services;

/// <summary>
/// Aylık Ev Uyum Skorlarını veritabanındaki kayıtlardan hesaplar ve HarmonyScores tablosuna yazar.
/// </summary>
public class HarmonyScoreService : ServiceBase
{
    /// <summary>Bu günden eski giderlerden kalan borç "gecikmiş" sayılır.</summary>
    private const int DebtGraceDays = 7;

    private readonly HarmonyScoreCalculator _calculator;

    public HarmonyScoreService(IUnitOfWork unitOfWork, HarmonyScoreCalculator calculator) : base(unitOfWork)
    {
        _calculator = calculator;
    }

    /// <summary>Verilen ay için evdeki aktif sakinlerin skorunu hesaplar, kaydeder ve döndürür.</summary>
    public async Task<List<ScoreResult>> CalculateMonthAsync(int actorUserId, int year, int month)
    {
        if (month is < 1 or > 12)
            throw new ValidationException("Ay 1 ile 12 arasında olmalıdır.", nameof(month));

        var actor = await GetActiveUserAsync(actorUserId);
        var houseId = actor.HouseId;

        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var debtCutoff = monthEnd.AddDays(-DebtGraceDays);

        var residents = await UnitOfWork.Repository<User>().FindAsync(u => u.HouseId == houseId && u.IsActive);
        var residentIds = residents.Select(r => r.Id).ToList();

        // Ödeme: ay sonundan 7 gün öncesine kadarki giderler ve ay sonuna kadarki onaylı transferler.
        var oldExpenses = await UnitOfWork.Repository<Expense>().Query()
            .Include(e => e.Shares)
            .Where(e => e.HouseId == houseId && e.Date <= debtCutoff)
            .ToListAsync();
        var payments = await UnitOfWork.Repository<Payment>().Query()
            .Where(p => p.HouseId == houseId && p.IsConfirmed && p.Date <= monthEnd)
            .ToListAsync();
        var oldBalances = BalanceCalculator.Calculate(residentIds, oldExpenses, payments);

        var monthlyShares = (await UnitOfWork.Repository<ExpenseShare>().Query()
                .Where(s => s.Expense!.HouseId == houseId && s.Expense.Date >= monthStart && s.Expense.Date <= monthEnd)
                .ToListAsync())
            .GroupBy(s => s.UserId)
            .ToDictionary(g => g.Key, g => g.Sum(s => s.ShareAmount));

        // Görev: ay içinde son tarihi olan atamalar.
        var assignments = await UnitOfWork.Repository<TaskAssignment>().Query()
            .Include(a => a.TaskTemplate)
            .Where(a => a.TaskTemplate!.HouseId == houseId && a.DueDate >= monthStart && a.DueDate <= monthEnd
                        && a.Status != AssignmentStatus.Skipped)
            .ToListAsync();

        // Stok: ay içinde alışveriş listesinden satın alınan ürünler.
        var boughtByUser = await UnitOfWork.Repository<ShoppingItem>().Query()
            .Where(s => s.HouseId == houseId && s.Status == ShoppingStatus.Bought && s.BoughtByUserId != null
                        && s.BoughtAt >= monthStart && s.BoughtAt < monthEnd.AddDays(1))
            .GroupBy(s => s.BoughtByUserId!.Value)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count);
        var fairItemsShare = residents.Count == 0 ? 0m : (decimal)boughtByUser.Values.Sum() / residents.Count;

        var results = new List<ScoreResult>();
        foreach (var resident in residents)
        {
            var own = assignments.Where(a => a.AssignedUserId == resident.Id).ToList();
            var context = new ScoreContext
            {
                UserId = resident.Id,
                OldDebt = Math.Max(0m, -oldBalances[resident.Id]),
                MonthlyShare = monthlyShares.GetValueOrDefault(resident.Id),
                AssignedPoints = own.Sum(a => a.TaskTemplate!.Points),
                OnTimePoints = own.Where(a => a.Status == AssignmentStatus.Done).Sum(a => a.TaskTemplate!.Points),
                LatePoints = own.Where(a => a.Status == AssignmentStatus.Late).Sum(a => a.TaskTemplate!.Points),
                ItemsBought = boughtByUser.GetValueOrDefault(resident.Id),
                FairItemsShare = fairItemsShare
            };

            results.Add(_calculator.Calculate(context));
        }

        await SaveAsync(results, year, month);
        return results;
    }

    /// <summary>Evdeki kayıtlı skorlar (grafik için), eskiden yeniye.</summary>
    public async Task<List<HarmonyScore>> GetScoreHistoryAsync(int actorUserId)
    {
        var actor = await GetActiveUserAsync(actorUserId);

        return await UnitOfWork.Repository<HarmonyScore>().Query()
            .Include(s => s.User)
            .Where(s => s.User!.HouseId == actor.HouseId)
            .OrderBy(s => s.Year).ThenBy(s => s.Month).ThenBy(s => s.UserId)
            .ToListAsync();
    }

    private async Task SaveAsync(IEnumerable<ScoreResult> results, int year, int month)
    {
        var repository = UnitOfWork.Repository<HarmonyScore>();

        foreach (var result in results)
        {
            // Aynı ay için skor varsa güncellenir, yoksa eklenir.
            var score = await repository.FirstOrDefaultAsync(s => s.UserId == result.UserId && s.Year == year && s.Month == month);
            if (score is null)
            {
                score = new HarmonyScore { UserId = result.UserId, Year = year, Month = month };
                repository.Add(score);
            }

            score.PaymentScore = result.Components.GetValueOrDefault("Ödeme");
            score.TaskScore = result.Components.GetValueOrDefault("Görev");
            score.StockScore = result.Components.GetValueOrDefault("Stok");
            score.TotalScore = result.Total;
        }

        await UnitOfWork.SaveChangesAsync();
    }
}
