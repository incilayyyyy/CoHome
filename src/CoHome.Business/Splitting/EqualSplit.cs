using CoHome.Business.Validation;
using CoHome.Entities.Enums;

namespace CoHome.Business.Splitting;

/// <summary>Gider tutarı katılımcılar arasında eşit bölünür.</summary>
public class EqualSplit : SplitStrategyBase
{
    public override SplitMethod Method => SplitMethod.Equal;

    protected override Dictionary<int, decimal> CalculateShares(SplitRequest request)
    {
        var total = Guard.Positive(request.TotalAmount, nameof(request.TotalAmount), "Gider tutarı");
        var participants = RequireParticipants(request);

        return DivideEqually(total, participants);
    }
}
