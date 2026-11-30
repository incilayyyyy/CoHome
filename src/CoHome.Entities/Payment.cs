using CoHome.Entities.Common;

namespace CoHome.Entities;

/// <summary>
/// Bir sakinin diğerine yaptığı para transferi (borç ödemesi).
/// Users tablosuna iki ayrı yabancı anahtarla bağlanır: gönderen ve alan.
/// </summary>
public class Payment : BaseEntity, IHouseScoped
{
    public int HouseId { get; set; }
    public House? House { get; set; }

    public int FromUserId { get; set; }
    public User? FromUser { get; set; }

    public int ToUserId { get; set; }
    public User? ToUser { get; set; }

    public decimal Amount { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;

    public string? Note { get; set; }

    /// <summary>Parayı alan kişi ödemeyi onayladı mı?</summary>
    public bool IsConfirmed { get; set; }
}
