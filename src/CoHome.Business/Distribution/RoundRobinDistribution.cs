namespace CoHome.Business.Distribution;

/// <summary>
/// Sırayla dağıtım: görevler sakinlere sırayla verilir, o gün müsait olmayan atlanır ve sırası korunur.
/// Basit ama zorluk farkını ve geçmiş yükü dikkate almaz; adil dağıtımla karşılaştırmak için vardır.
/// </summary>
public class RoundRobinDistribution : ITaskDistributionStrategy
{
    public string Name => "Sırayla dağıtım";

    public DistributionResult Distribute(DistributionInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var result = new DistributionResult();
        var load = input.ResidentIds.ToDictionary(id => id, id => input.PastLoad.GetValueOrDefault(id));

        // Sıra: görev alan kişi sıranın sonuna geçer. Müsait olmadığı için atlanan kişi sırasını kaybetmez.
        var rotation = new List<int>(input.ResidentIds);

        foreach (var slot in input.Slots.OrderBy(s => s.DueDate).ThenBy(s => s.TaskTemplateId))
        {
            var chosen = rotation.Cast<int?>()
                .FirstOrDefault(id => !input.Unavailable.Any(u => u.UserId == id && u.Covers(slot.DueDate)));

            if (chosen is int userId)
            {
                result.Assignments.Add(new ProposedAssignment(slot, userId));
                load[userId] += slot.Points;
                rotation.Remove(userId);
                rotation.Add(userId);
            }
            else
            {
                result.Unassigned.Add(slot);
            }
        }

        foreach (var (id, value) in load)
            result.FinalLoad[id] = value;

        return result;
    }
}
