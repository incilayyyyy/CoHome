using CoHome.Entities.Common;
using CoHome.Entities.Enums;

namespace CoHome.Entities;

/// <summary>
/// Yüklenen fiş fotoğrafı ve yapay zekanın ondan okuduğu bilgiler.
/// Kullanıcı onaylayınca bir Expense'e dönüşür (1-1).
/// </summary>
public class Receipt : BaseEntity, IHouseScoped
{
    public int HouseId { get; set; }
    public House? House { get; set; }

    public int UploadedByUserId { get; set; }
    public User? UploadedByUser { get; set; }

    /// <summary>Görselin diskteki yolu (repo dışında, %LocalAppData%\CoHome\receipts).</summary>
    public string ImagePath { get; set; } = string.Empty;

    public string? StoreName { get; set; }

    public DateTime? ReceiptDate { get; set; }

    public decimal? DetectedTotal { get; set; }

    /// <summary>YZ'nin döndürdüğü ham JSON; hata ayıklama ve rapor için saklanır.</summary>
    public string? RawAiJson { get; set; }

    public ReceiptStatus Status { get; set; } = ReceiptStatus.Pending;

    public Expense? Expense { get; set; }
}
