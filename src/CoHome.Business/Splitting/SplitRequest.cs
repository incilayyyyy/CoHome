using CoHome.Entities;

namespace CoHome.Business.Splitting;

/// <summary>
/// Bölüştürme için gereken bilgiler. Hangi alanların dolu olması gerektiği yönteme göre değişir.
/// </summary>
public class SplitRequest
{
    /// <summary>Giderin toplam tutarı (eşit ve yüzdelik bölüşmede kullanılır).</summary>
    public decimal TotalAmount { get; init; }

    /// <summary>Gideri paylaşan sakinlerin Id'leri.</summary>
    public IReadOnlyList<int> ParticipantIds { get; init; } = Array.Empty<int>();

    /// <summary>Yüzdelik bölüşmede kişi başı yüzde (UserId → yüzde). Toplam 100 olmalı.</summary>
    public IReadOnlyDictionary<int, decimal> Percentages { get; init; } = new Dictionary<int, decimal>();

    /// <summary>Kalem bazlı bölüşmede giderin kalemleri.</summary>
    public IReadOnlyList<ExpenseItem> Items { get; init; } = Array.Empty<ExpenseItem>();
}
