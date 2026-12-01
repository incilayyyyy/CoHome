namespace CoHome.Business.Scoring;

/// <summary>
/// Ödeme düzeni: 7 günden eski borcu yoksa 1; varsa 1 − (eski borç / aylık pay), en az 0.
/// </summary>
public class PaymentScore : IScoreComponent
{
    public PaymentScore(decimal weight = 0.4m) => Weight = weight;

    public string Name => "Ödeme";

    public decimal Weight { get; }

    public decimal Calculate(ScoreContext context)
    {
        if (context.OldDebt <= 0)
            return 1m;

        if (context.MonthlyShare <= 0)
            return 0m;

        return Math.Clamp(1m - context.OldDebt / context.MonthlyShare, 0m, 1m);
    }
}
