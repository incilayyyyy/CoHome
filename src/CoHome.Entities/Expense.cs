using CoHome.Entities.Common;
using CoHome.Entities.Enums;

namespace CoHome.Entities;

/// <summary>
/// Bir sakinin ev için yaptığı harcama. Kimin ne kadar payı olduğu ExpenseShares tablosunda tutulur.
/// Kapsülleme: TotalAmount dışarıdan doğrudan yazılamaz, kalemler yalnızca AddItem() ile eklenir.
/// </summary>
public class Expense : BaseEntity, IHouseScoped
{
    private readonly List<ExpenseItem> _items = new();
    private readonly List<ExpenseShare> _shares = new();

    public int HouseId { get; set; }
    public House? House { get; set; }

    public int PaidByUserId { get; set; }
    public User? PaidByUser { get; set; }

    public int CategoryId { get; set; }
    public ExpenseCategory? Category { get; set; }

    /// <summary>Gider bir fişten oluşturulduysa o fiş (yoksa null).</summary>
    public int? ReceiptId { get; set; }
    public Receipt? Receipt { get; set; }

    public string Title { get; set; } = string.Empty;

    public decimal TotalAmount { get; private set; }

    public DateTime Date { get; set; } = DateTime.Today;

    public SplitMethod SplitMethod { get; set; } = SplitMethod.Equal;

    public IReadOnlyCollection<ExpenseItem> Items => _items.AsReadOnly();

    public IReadOnlyCollection<ExpenseShare> Shares => _shares.AsReadOnly();

    /// <summary>Kalem girilmeyen giderlerde toplam tutarı belirler.</summary>
    public void SetTotalAmount(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Gider tutarı sıfırdan büyük olmalıdır.");

        if (_items.Count > 0)
            throw new InvalidOperationException("Kalemleri olan bir giderin toplamı kalemlerden hesaplanır.");

        TotalAmount = amount;
    }

    /// <summary>Gidere kalem ekler ve toplamı kalemlerden yeniden hesaplar.</summary>
    public void AddItem(ExpenseItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
        TotalAmount = _items.Sum(i => i.Amount);
    }

    public void AddShare(ExpenseShare share)
    {
        ArgumentNullException.ThrowIfNull(share);

        if (_shares.Any(s => s.UserId == share.UserId))
            throw new InvalidOperationException("Bir sakinin aynı giderde yalnızca bir payı olabilir.");

        _shares.Add(share);
    }

    /// <summary>Payların toplamı gider tutarına eşit mi? (1 kuruşluk yuvarlama farkına izin verilir.)</summary>
    public bool SharesAreBalanced() => Math.Abs(_shares.Sum(s => s.ShareAmount) - TotalAmount) <= 0.01m;
}
