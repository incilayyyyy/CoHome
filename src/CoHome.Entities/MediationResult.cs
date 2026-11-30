using CoHome.Entities.Common;

namespace CoHome.Entities;

/// <summary>
/// YZ arabulucunun bir şikayet için ürettiği tarafsız özet ve öneri.
/// </summary>
public class MediationResult : BaseEntity
{
    public int ComplaintId { get; set; }
    public Complaint? Complaint { get; set; }

    public string Summary { get; set; } = string.Empty;

    /// <summary>Önerilen eylemler (görev ata, görev değiştir) JSON olarak.</summary>
    public string? SuggestionJson { get; set; }

    /// <summary>Hangi YZ modeliyle üretildiği (ör. gemini-2.5-flash).</summary>
    public string? ModelName { get; set; }

    public DateTime? AppliedAt { get; set; }

    public int? AppliedByUserId { get; set; }
    public User? AppliedByUser { get; set; }

    public bool IsApplied => AppliedAt.HasValue;
}
