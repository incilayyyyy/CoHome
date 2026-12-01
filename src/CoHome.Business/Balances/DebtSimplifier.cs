namespace CoHome.Business.Balances;

/// <summary>
/// Net bakiyelerden olabildiğince az sayıda transferle herkesin hesabını kapatan ödeme listesi çıkarır.
///
/// Açgözlü (greedy) yöntem: en çok borcu olan kişi, en çok alacağı olan kişiye ikisinin küçüğü kadar öder.
/// Sıfırlanan taraf listeden çıkar, diğeri kalan tutarla geri girer. Sonuç en fazla n − 1 transferdir.
/// Kesin en az transfer sayısını bulmak genel durumda NP-zor bir problem olduğu için bu yaklaşım seçildi.
/// </summary>
public class DebtSimplifier
{
    /// <summary>Bu tutarın altındaki farklar (kuruş yuvarlamaları) yok sayılır.</summary>
    private const decimal Tolerance = 0.01m;

    public List<Transfer> Simplify(IReadOnlyDictionary<int, decimal> balances)
    {
        ArgumentNullException.ThrowIfNull(balances);

        var total = balances.Values.Sum();
        if (Math.Abs(total) > Tolerance * balances.Count)
            throw new ArgumentException($"Bakiyelerin toplamı 0 olmalı (şu an {total}).", nameof(balances));

        // PriorityQueue en küçük önceliği önce verir; en büyük tutarın önde olması için öncelik eksi tutardır.
        var creditors = new PriorityQueue<int, decimal>();
        var debtors = new PriorityQueue<int, decimal>();
        var remaining = new Dictionary<int, decimal>();

        foreach (var (userId, balance) in balances)
        {
            var rounded = Math.Round(balance, 2);
            if (rounded > Tolerance)
            {
                creditors.Enqueue(userId, -rounded);
                remaining[userId] = rounded;
            }
            else if (rounded < -Tolerance)
            {
                debtors.Enqueue(userId, rounded); // zaten eksi: en büyük borç önde
                remaining[userId] = -rounded;
            }
        }

        var transfers = new List<Transfer>();

        while (creditors.Count > 0 && debtors.Count > 0)
        {
            var creditor = creditors.Dequeue();
            var debtor = debtors.Dequeue();

            var amount = Math.Min(remaining[creditor], remaining[debtor]);
            transfers.Add(new Transfer(debtor, creditor, amount));

            remaining[creditor] -= amount;
            remaining[debtor] -= amount;

            if (remaining[creditor] > Tolerance)
                creditors.Enqueue(creditor, -remaining[creditor]);
            if (remaining[debtor] > Tolerance)
                debtors.Enqueue(debtor, -remaining[debtor]);
        }

        return transfers;
    }
}
