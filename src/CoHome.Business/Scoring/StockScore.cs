namespace CoHome.Business.Scoring;

/// <summary>
/// Ortak stoka katkı: kişinin satın aldığı ürün sayısı / kişi başı adil pay, en fazla 1.
/// O ay evde hiç alışveriş yapılmadıysa herkes 1 alır.
/// </summary>
public class StockScore : IScoreComponent
{
    public StockScore(decimal weight = 0.2m) => Weight = weight;

    public string Name => "Stok";

    public decimal Weight { get; }

    public decimal Calculate(ScoreContext context)
    {
        if (context.FairItemsShare <= 0)
            return 1m;

        return Math.Clamp(context.ItemsBought / context.FairItemsShare, 0m, 1m);
    }
}
