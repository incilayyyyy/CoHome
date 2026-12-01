namespace CoHome.Business.Scoring;

/// <summary>
/// Ev Uyum Skorunun bir bileşeni. Her bileşen 0 ile 1 arasında bir değer üretir.
/// </summary>
public interface IScoreComponent
{
    string Name { get; }

    /// <summary>Toplam skordaki ağırlığı (tüm ağırlıkların toplamı 1).</summary>
    decimal Weight { get; }

    decimal Calculate(ScoreContext context);
}
