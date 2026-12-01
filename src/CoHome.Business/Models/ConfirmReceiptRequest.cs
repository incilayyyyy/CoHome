namespace CoHome.Business.Models;

/// <summary>
/// Kullanıcının fiş ekranında düzelttiği ve onayladığı bilgiler.
/// </summary>
public class ConfirmReceiptRequest
{
    public string Title { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;

    /// <summary>Ortak kalemleri paylaşacak sakinler.</summary>
    public List<int> ParticipantIds { get; set; } = new();

    public List<ExpenseItemInput> Items { get; set; } = new();

    /// <summary>Fişteki ürünlerden stoka eklenecekler (InventoryItemId → miktar).</summary>
    public Dictionary<int, decimal> InventoryIncrements { get; set; } = new();
}
