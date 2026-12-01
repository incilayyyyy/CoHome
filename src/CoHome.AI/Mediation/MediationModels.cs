namespace CoHome.AI.Mediation;

/// <summary>Bir sakinin son dönemdeki görev sayıları (arabulucuya gerçek veri olarak verilir).</summary>
public record ResidentTaskStats(int UserId, string FullName, int Assigned, int CompletedOnTime, int CompletedLate, int Missed);

/// <summary>Arabulucuya verilen girdi.</summary>
public class MediationInput
{
    public string ComplaintTitle { get; init; } = string.Empty;

    public string ComplaintText { get; init; } = string.Empty;

    public int AuthorUserId { get; init; }

    public int? TargetUserId { get; init; }

    public IReadOnlyList<ResidentTaskStats> Residents { get; init; } = Array.Empty<ResidentTaskStats>();

    /// <summary>Evdeki görev adları; öneriler yalnızca bunlardan biri için yapılabilir.</summary>
    public IReadOnlyList<string> TaskNames { get; init; } = Array.Empty<string>();

    public DateTime Today { get; init; } = DateTime.Today;

    public int PeriodDays { get; init; } = 30;
}

public enum MediationActionType
{
    /// <summary>Bir görevi belirli bir tarihte bir sakine ata.</summary>
    Assign = 1,

    /// <summary>İki sakinin bir görevdeki sıradaki atamalarını değiştir.</summary>
    Swap = 2
}

/// <summary>Uygulamaya hazır, gerçek kişilere çevrilmiş öneri eylemi.</summary>
public record MediationAction(MediationActionType Type, string TaskName, int UserId, int? OtherUserId, DateTime? DueDate);

/// <summary>Arabulucunun sonucu (isimler gerçek isimlere geri çevrilmiş halde).</summary>
public class MediationOutcome
{
    public string Summary { get; set; } = string.Empty;

    public List<string> Facts { get; set; } = new();

    public string Suggestion { get; set; } = string.Empty;

    public List<MediationAction> Actions { get; set; } = new();

    /// <summary>Modelin anonim haldeki ham yanıtı.</summary>
    public string RawJson { get; set; } = string.Empty;

    public string ModelName { get; set; } = string.Empty;
}
