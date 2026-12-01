namespace CoHome.Business.Scoring;

/// <summary>
/// Bir sakinin bir aylık skorunu hesaplamak için gereken ham sayılar.
/// Veritabanından servis tarafından doldurulur; skor bileşenleri yalnızca bu sayılarla çalışır,
/// bu sayede veritabanı olmadan da kolayca test edilebilirler.
/// </summary>
public class ScoreContext
{
    public int UserId { get; init; }

    // Ödeme
    /// <summary>Ay sonunda, 7 günden eski giderlerden kalan borç (borç yoksa 0).</summary>
    public decimal OldDebt { get; init; }

    /// <summary>Kişinin o ayki giderlerdeki toplam payı.</summary>
    public decimal MonthlyShare { get; init; }

    // Görev
    public decimal AssignedPoints { get; init; }
    public decimal OnTimePoints { get; init; }
    public decimal LatePoints { get; init; }

    // Stok
    /// <summary>Kişinin o ay alışveriş listesinden satın aldığı ürün sayısı.</summary>
    public int ItemsBought { get; init; }

    /// <summary>Evde o ay satın alınan toplam ürün sayısı / aktif sakin sayısı.</summary>
    public decimal FairItemsShare { get; init; }
}
