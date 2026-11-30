using CoHome.Entities.Common;

namespace CoHome.Entities;

/// <summary>
/// Giderin tek bir kalemi (ör. fişteki "Deterjan 2 x 45 TL").
/// </summary>
public class ExpenseItem : BaseEntity
{
    public int ExpenseId { get; set; }
    public Expense? Expense { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Quantity { get; private set; } = 1;

    public decimal UnitPrice { get; private set; }

    public decimal Amount { get; private set; }

    /// <summary>Kalem ev için ortak mı, yoksa tek bir kişinin mi?</summary>
    public bool IsShared { get; set; } = true;

    /// <summary>Kişisel kalemde kalemin sahibi.</summary>
    public int? OwnerUserId { get; set; }
    public User? OwnerUser { get; set; }

    // EF Core için
    private ExpenseItem() { }

    public ExpenseItem(string name, decimal quantity, decimal unitPrice)
    {
        Name = name;
        SetPrice(quantity, unitPrice);
    }

    public void SetPrice(decimal quantity, decimal unitPrice)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Adet sıfırdan büyük olmalıdır.");
        if (unitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Birim fiyat eksi olamaz.");

        Quantity = quantity;
        UnitPrice = unitPrice;
        Amount = Math.Round(quantity * unitPrice, 2);
    }
}
