using CoHome.Entities;

namespace CoHome.Business.Balances;

/// <summary>
/// Her sakinin net bakiyesini hesaplar:
/// ödediği giderler − kendi payları + gönderdiği transferler − aldığı transferler.
/// Pozitif bakiye alacaklı, negatif bakiye borçlu demektir. Bakiyelerin toplamı her zaman 0'dır.
/// </summary>
public static class BalanceCalculator
{
    /// <param name="userIds">Bakiyesi hesaplanacak sakinler (borcu/alacağı olmasa da listede yer alırlar).</param>
    /// <param name="expenses">Payları (Shares) yüklenmiş giderler.</param>
    /// <param name="payments">Yalnızca onaylanmış transferler hesaba katılır.</param>
    public static Dictionary<int, decimal> Calculate(
        IEnumerable<int> userIds,
        IEnumerable<Expense> expenses,
        IEnumerable<Payment> payments)
    {
        var balances = userIds.Distinct().ToDictionary(id => id, _ => 0m);

        foreach (var expense in expenses)
        {
            Add(balances, expense.PaidByUserId, expense.TotalAmount);
            foreach (var share in expense.Shares)
                Add(balances, share.UserId, -share.ShareAmount);
        }

        foreach (var payment in payments.Where(p => p.IsConfirmed))
        {
            Add(balances, payment.FromUserId, payment.Amount);
            Add(balances, payment.ToUserId, -payment.Amount);
        }

        return balances;
    }

    private static void Add(Dictionary<int, decimal> balances, int userId, decimal amount) =>
        balances[userId] = balances.GetValueOrDefault(userId) + amount;
}
