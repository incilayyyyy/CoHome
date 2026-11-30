using CoHome.Entities.Common;

namespace CoHome.Entities;

/// <summary>
/// Evdeki tekrarlayan bir işin tanımı (ör. "Banyo temizliği, haftada bir").
/// </summary>
public class TaskTemplate : BaseEntity, IHouseScoped
{
    public int HouseId { get; set; }
    public House? House { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>1 (kolay) ile 5 (zor) arası.</summary>
    public int Difficulty { get; set; } = 1;

    public int EstimatedMinutes { get; set; } = 15;

    /// <summary>Kaç günde bir tekrarlandığı (7 = haftalık).</summary>
    public int RecurrenceDays { get; set; } = 7;

    /// <summary>Adil dağıtımda kullanılan görev puanı: zorluk × süre / 15 dk.</summary>
    public decimal Points => Difficulty * EstimatedMinutes / 15m;

    public ICollection<TaskAssignment> Assignments { get; set; } = new List<TaskAssignment>();
}
