using CoHome.Business.Validation;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;

namespace CoHome.Business.Splitting;

/// <summary>
/// Her katılımcıya belirlenen yüzde kadar pay düşer (ör. büyük odada kalan %40, diğerleri %30).
/// </summary>
public class PercentageSplit : SplitStrategyBase
{
    public override SplitMethod Method => SplitMethod.Percentage;

    protected override Dictionary<int, decimal> CalculateShares(SplitRequest request)
    {
        var total = Guard.Positive(request.TotalAmount, nameof(request.TotalAmount), "Gider tutarı");
        var percentages = request.Percentages;

        if (percentages.Count == 0)
            throw new ValidationException("Yüzdelik bölüşmede her sakinin yüzdesi girilmelidir.");

        if (percentages.Values.Any(p => p < 0))
            throw new ValidationException("Yüzdeler eksi olamaz.");

        var sum = percentages.Values.Sum();
        if (Math.Abs(sum - 100m) > 0.01m)
            throw new ValidationException($"Yüzdelerin toplamı 100 olmalıdır (şu an {sum:0.##}).");

        var result = percentages.ToDictionary(
            p => p.Key,
            p => Math.Round(total * p.Value / 100m, 2, MidpointRounding.AwayFromZero));

        // Yuvarlamadan kalan kuruş farkı en büyük paya eklenir ki toplam tam tutsun.
        var difference = total - result.Values.Sum();
        if (difference != 0)
        {
            var largest = result.OrderByDescending(r => r.Value).First().Key;
            result[largest] += difference;
        }

        return result;
    }
}
