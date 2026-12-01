using CoHome.Business.Balances;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoHome.Business.Services;

/// <summary>
/// Evdeki net bakiyeler ve "borcu sadeleştir" önerisi.
/// </summary>
public class BalanceService : ServiceBase
{
    private readonly DebtSimplifier _debtSimplifier;

    public BalanceService(IUnitOfWork unitOfWork, DebtSimplifier debtSimplifier) : base(unitOfWork)
    {
        _debtSimplifier = debtSimplifier;
    }

    /// <summary>Sakin başına net bakiye (UserId → tutar). Pasif sakinlerin kapanmamış hesabı da gösterilir.</summary>
    public async Task<Dictionary<int, decimal>> GetBalancesAsync(int actorUserId, DateTime? until = null)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        return await CalculateHouseBalancesAsync(actor.HouseId, until);
    }

    public async Task<List<Transfer>> GetSimplifiedTransfersAsync(int actorUserId)
    {
        var balances = await GetBalancesAsync(actorUserId);
        return _debtSimplifier.Simplify(balances);
    }

    internal async Task<Dictionary<int, decimal>> CalculateHouseBalancesAsync(int houseId, DateTime? until = null)
    {
        var userIds = await UnitOfWork.Repository<User>().Query()
            .Where(u => u.HouseId == houseId)
            .Select(u => u.Id)
            .ToListAsync();

        var expenseQuery = UnitOfWork.Repository<Expense>().Query()
            .Include(e => e.Shares)
            .Where(e => e.HouseId == houseId);
        var paymentQuery = UnitOfWork.Repository<Payment>().Query()
            .Where(p => p.HouseId == houseId && p.IsConfirmed);

        if (until.HasValue)
        {
            expenseQuery = expenseQuery.Where(e => e.Date <= until.Value);
            paymentQuery = paymentQuery.Where(p => p.Date <= until.Value);
        }

        var balances = BalanceCalculator.Calculate(userIds, await expenseQuery.ToListAsync(), await paymentQuery.ToListAsync());

        // Bakiyesi sıfır olan pasif sakinler listede gösterilmez.
        var inactiveIds = await UnitOfWork.Repository<User>().Query()
            .Where(u => u.HouseId == houseId && !u.IsActive)
            .Select(u => u.Id)
            .ToListAsync();
        foreach (var id in inactiveIds.Where(id => balances[id] == 0))
            balances.Remove(id);

        return balances;
    }
}
