namespace CoHome.Business.Distribution;

/// <summary>Dağıtılacak tek bir iş: hangi görev, hangi gün, kaç puan.</summary>
public record TaskSlot(int TaskTemplateId, string TaskName, DateTime DueDate, decimal Points);

/// <summary>Sakinin müsait olmadığı dönem.</summary>
public record UnavailablePeriod(int UserId, DateTime Start, DateTime End)
{
    public bool Covers(DateTime day) => day.Date >= Start.Date && day.Date <= End.Date;
}

/// <summary>Dağıtım algoritmasına verilen her şey.</summary>
public class DistributionInput
{
    public IReadOnlyList<TaskSlot> Slots { get; init; } = Array.Empty<TaskSlot>();

    /// <summary>Görev alabilecek sakinler (sıra önemli: eşitlikte ve sırayla dağıtımda kullanılır).</summary>
    public IReadOnlyList<int> ResidentIds { get; init; } = Array.Empty<int>();

    public IReadOnlyList<UnavailablePeriod> Unavailable { get; init; } = Array.Empty<UnavailablePeriod>();

    /// <summary>Son haftalardaki ağırlıklı yük (UserId → puan). Yükü az olan önce görev alır.</summary>
    public IReadOnlyDictionary<int, decimal> PastLoad { get; init; } = new Dictionary<int, decimal>();

    /// <summary>
    /// Her görevi son iki haftada kimlerin yaptığı (TaskTemplateId → [önceki hafta, ondan önceki hafta]).
    /// Aynı görev aynı kişiye üç hafta üst üste verilmez.
    /// </summary>
    public IReadOnlyDictionary<int, IReadOnlyList<int>> RecentAssignees { get; init; } = new Dictionary<int, IReadOnlyList<int>>();
}

/// <summary>Önerilen bir atama.</summary>
public record ProposedAssignment(TaskSlot Slot, int UserId);

/// <summary>Dağıtım sonucu: öneriler, kimseye verilemeyen işler ve son yükler.</summary>
public class DistributionResult
{
    public List<ProposedAssignment> Assignments { get; } = new();

    /// <summary>O gün hiçbir sakin müsait olmadığı için atanamayan işler.</summary>
    public List<TaskSlot> Unassigned { get; } = new();

    /// <summary>Dağıtım sonrasında her sakinin toplam yükü (geçmiş + bu hafta).</summary>
    public Dictionary<int, decimal> FinalLoad { get; } = new();
}
