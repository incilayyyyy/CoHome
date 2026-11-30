using CoHome.Entities.Common;

namespace CoHome.Entities;

/// <summary>
/// Öğrenci evi. Diğer tüm veriler (oda, sakin, gider, görev...) bir eve bağlıdır.
/// </summary>
public class House : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Address { get; set; }

    /// <summary>Yeni sakinlerin eve katılırken girdiği 6 karakterlik benzersiz kod.</summary>
    public string InviteCode { get; set; } = string.Empty;

    public string Currency { get; set; } = "TRY";

    public ICollection<Room> Rooms { get; set; } = new List<Room>();

    public ICollection<User> Users { get; set; } = new List<User>();
}
