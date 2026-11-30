using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;

namespace CoHome.Business.Splitting;

/// <summary>
/// Kalem bazlı bölüşme: ortak kalemler katılımcılar arasında eşit bölünür,
/// kişisel kalemler yalnızca sahibine yazılır. Fişten gider oluştururken kullanılır.
/// </summary>
public class ItemizedSplit : SplitStrategyBase
{
    public override SplitMethod Method => SplitMethod.Itemized;

    protected override Dictionary<int, decimal> CalculateShares(SplitRequest request)
    {
        if (request.Items.Count == 0)
            throw new ValidationException("Kalem bazlı bölüşmede en az bir kalem girilmelidir.");

        var sharedTotal = request.Items.Where(i => i.IsShared).Sum(i => i.Amount);
        var participants = sharedTotal > 0 ? RequireParticipants(request) : request.ParticipantIds.Distinct().ToList();

        var result = DivideEqually(sharedTotal, participants);

        foreach (var item in request.Items.Where(i => !i.IsShared))
        {
            if (item.OwnerUserId is not int ownerId)
                throw new ValidationException($"\"{item.Name}\" kişisel kalem olarak işaretlendi ama sahibi seçilmedi.");

            result[ownerId] = result.GetValueOrDefault(ownerId) + item.Amount;
        }

        return result;
    }
}
