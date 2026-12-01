namespace CoHome.AI.Receipts;

/// <summary>Fiş fotoğrafından okunan bilgiler. Kullanıcı onaylamadan önce ekranda düzeltilebilir.</summary>
public class ReceiptReadResult
{
    public string? StoreName { get; set; }

    public DateTime? Date { get; set; }

    /// <summary>Fişte yazan toplam (okunamadıysa kalemlerin toplamı).</summary>
    public decimal Total { get; set; }

    public List<ReceiptLine> Items { get; set; } = new();

    /// <summary>Kullanıcıya gösterilecek uyarılar (ör. kalemler toplamı fiş toplamını tutmuyor).</summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>Modelin ham yanıtı; Receipts tablosunda saklanır.</summary>
    public string RawJson { get; set; } = string.Empty;

    public string ModelName { get; set; } = string.Empty;

    public decimal ItemsTotal => Items.Sum(i => i.Amount);
}

public class ReceiptLine
{
    public string Name { get; set; } = string.Empty;

    public decimal Quantity { get; set; } = 1;

    public decimal UnitPrice { get; set; }

    public decimal Amount { get; set; }

    /// <summary>Modelin önerdiği gider kategorisi (evin kategorilerinden biri).</summary>
    public string? SuggestedCategory { get; set; }

    /// <summary>Modelin önerisi: ortak mı, kişisel mi?</summary>
    public bool IsShared { get; set; } = true;

    /// <summary>Önerinin kısa gerekçesi.</summary>
    public string? Reason { get; set; }

    /// <summary>Stoktaki bir ürünle eşleştiyse o ürünün adı.</summary>
    public string? MatchedInventoryName { get; set; }
}
