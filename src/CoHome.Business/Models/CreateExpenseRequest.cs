using CoHome.Entities.Enums;

namespace CoHome.Business.Models;

/// <summary>
/// Gider ekleme formundan gelen bilgiler.
/// </summary>
public class CreateExpenseRequest
{
    /// <summary>Gideri ödeyen sakin. Sakinler yalnızca kendi ödedikleri gideri girebilir, yönetici herkes için girebilir.</summary>
    public int PaidByUserId { get; set; }

    public int CategoryId { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime Date { get; set; } = DateTime.Today;

    public SplitMethod SplitMethod { get; set; } = SplitMethod.Equal;

    /// <summary>Eşit ve yüzdelik bölüşmede toplam tutar. Kalem bazlıda kalemlerden hesaplanır.</summary>
    public decimal TotalAmount { get; set; }

    public List<int> ParticipantIds { get; set; } = new();

    /// <summary>Yüzdelik bölüşmede UserId → yüzde.</summary>
    public Dictionary<int, decimal> Percentages { get; set; } = new();

    public List<ExpenseItemInput> Items { get; set; } = new();

    /// <summary>Gider bir fişten oluşturuluyorsa o fişin Id'si.</summary>
    public int? ReceiptId { get; set; }
}

public class ExpenseItemInput
{
    public string Name { get; set; } = string.Empty;

    public decimal Quantity { get; set; } = 1;

    public decimal UnitPrice { get; set; }

    public bool IsShared { get; set; } = true;

    public int? OwnerUserId { get; set; }
}
