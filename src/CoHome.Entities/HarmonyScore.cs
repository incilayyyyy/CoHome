using CoHome.Entities.Common;

namespace CoHome.Entities;

/// <summary>
/// Bir sakinin aylık Ev Uyum Skoru. Bileşenler 0-1, toplam 0-100 arasıdır.
/// </summary>
public class HarmonyScore : BaseEntity
{
    public int UserId { get; set; }
    public User? User { get; set; }

    public int Year { get; set; }

    public int Month { get; set; }

    public decimal PaymentScore { get; set; }

    public decimal TaskScore { get; set; }

    public decimal StockScore { get; set; }

    public decimal TotalScore { get; set; }
}
