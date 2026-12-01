namespace CoHome.Business.Distribution;

/// <summary>
/// Adil (yük dengeli) dağıtım:
/// 1. Görevler puanı büyükten küçüğe sıralanır.
/// 2. Her görev, o gün müsait olan (sınav haftası ya da seyahatte olmayan) en düşük yüklü sakine verilir.
/// 3. Aynı görev aynı kişiye üç hafta üst üste verilmez.
/// Sınav haftasında görev almayan sakinin geçmiş yükü düşük kalır; bu yüzden sonraki haftalarda
/// kendiliğinden daha fazla görev alır (telafi).
/// </summary>
public class LoadBalancedDistribution : ITaskDistributionStrategy
{
    public string Name => "Adil dağıtım (yüke göre)";

    public DistributionResult Distribute(DistributionInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var result = new DistributionResult();
        var load = input.ResidentIds.ToDictionary(id => id, id => input.PastLoad.GetValueOrDefault(id));
        var order = input.ResidentIds.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);

        var slots = input.Slots
            .OrderByDescending(s => s.Points)
            .ThenBy(s => s.DueDate)
            .ThenBy(s => s.TaskTemplateId);

        foreach (var slot in slots)
        {
            var available = input.ResidentIds
                .Where(id => !input.Unavailable.Any(u => u.UserId == id && u.Covers(slot.DueDate)))
                .ToList();

            if (available.Count == 0)
            {
                result.Unassigned.Add(slot);
                continue;
            }

            // Önce "üç hafta üst üste" kuralına uyanlar arasından seç; kimse kalmazsa kural esnetilir.
            var candidates = available.Where(id => !WouldBeThirdInARow(input, slot.TaskTemplateId, id)).ToList();
            if (candidates.Count == 0)
                candidates = available;

            // Öncelik kuyruğu: en düşük yük önde, eşitlikte listedeki sıra.
            var queue = new PriorityQueue<int, (decimal Load, int Order)>();
            foreach (var id in candidates)
                queue.Enqueue(id, (load[id], order[id]));

            var chosen = queue.Dequeue();
            result.Assignments.Add(new ProposedAssignment(slot, chosen));
            load[chosen] += slot.Points;
        }

        foreach (var (id, value) in load)
            result.FinalLoad[id] = value;

        return result;
    }

    private static bool WouldBeThirdInARow(DistributionInput input, int taskTemplateId, int userId) =>
        input.RecentAssignees.TryGetValue(taskTemplateId, out var recent)
        && recent.Count >= 2
        && recent[0] == userId
        && recent[1] == userId;
}
