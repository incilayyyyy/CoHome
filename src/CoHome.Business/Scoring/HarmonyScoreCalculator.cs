namespace CoHome.Business.Scoring;

/// <summary>Bir sakinin skor sonucu: bileşen değerleri (0-1) ve toplam (0-100).</summary>
public record ScoreResult(int UserId, IReadOnlyDictionary<string, decimal> Components, decimal Total);

/// <summary>
/// Ev Uyum Skorunu bileşenlerden hesaplar: toplam = 100 × Σ (ağırlık × bileşen).
/// Bileşenler IScoreComponent arayüzüyle verilir; yeni bir bileşen eklemek bu sınıfı değiştirmeyi gerektirmez.
/// </summary>
public class HarmonyScoreCalculator
{
    private readonly IReadOnlyList<IScoreComponent> _components;

    public HarmonyScoreCalculator() : this(new IScoreComponent[] { new PaymentScore(), new TaskScore(), new StockScore() })
    {
    }

    public HarmonyScoreCalculator(IEnumerable<IScoreComponent> components)
    {
        _components = components.ToList();

        var totalWeight = _components.Sum(c => c.Weight);
        if (_components.Count == 0 || Math.Abs(totalWeight - 1m) > 0.001m)
            throw new ArgumentException("Skor bileşenlerinin ağırlıkları toplamı 1 olmalıdır.", nameof(components));
    }

    public IReadOnlyList<IScoreComponent> Components => _components;

    public ScoreResult Calculate(ScoreContext context)
    {
        var values = _components.ToDictionary(c => c.Name, c => Math.Round(c.Calculate(context), 3));
        var total = Math.Round(100m * _components.Sum(c => c.Weight * values[c.Name]), 2);

        return new ScoreResult(context.UserId, values, total);
    }

    /// <summary>Ev skoru, aktif sakinlerin skorlarının ortalamasıdır.</summary>
    public static decimal HouseAverage(IEnumerable<ScoreResult> results)
    {
        var list = results.ToList();
        return list.Count == 0 ? 0m : Math.Round(list.Average(r => r.Total), 2);
    }
}
