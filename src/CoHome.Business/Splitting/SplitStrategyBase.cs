using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;

namespace CoHome.Business.Splitting;

/// <summary>
/// Stratejilerin ortak kodu: katılımcı kontrolü ve kuruş yuvarlaması.
/// </summary>
public abstract class SplitStrategyBase : ISplitStrategy
{
    public abstract SplitMethod Method { get; }

    public Dictionary<int, decimal> Calculate(SplitRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return CalculateShares(request);
    }

    protected abstract Dictionary<int, decimal> CalculateShares(SplitRequest request);

    protected static IReadOnlyList<int> RequireParticipants(SplitRequest request)
    {
        var participants = request.ParticipantIds.Distinct().ToList();

        if (participants.Count == 0)
            throw new ValidationException("Gideri paylaşacak en az bir sakin seçilmelidir.");

        return participants;
    }

    /// <summary>
    /// Tutarı kişilere eşit böler. Kuruş bölünemediği için artan kuruşlar sırayla ilk kişilere eklenir.
    /// Örnek: 100 TL / 3 kişi → 33,34 + 33,33 + 33,33.
    /// </summary>
    protected static Dictionary<int, decimal> DivideEqually(decimal amount, IReadOnlyList<int> userIds)
    {
        var result = userIds.ToDictionary(id => id, _ => 0m);
        if (userIds.Count == 0 || amount == 0)
            return result;

        var totalCents = (long)Math.Round(amount * 100, MidpointRounding.AwayFromZero);
        var baseCents = totalCents / userIds.Count;
        var remainder = totalCents % userIds.Count;

        for (var i = 0; i < userIds.Count; i++)
        {
            var cents = baseCents + (i < remainder ? 1 : 0);
            result[userIds[i]] = cents / 100m;
        }

        return result;
    }
}
