using CoHome.Entities.Enums;

namespace CoHome.Business.Splitting;

/// <summary>
/// Seçilen bölüşme yöntemine uygun stratejiyi verir.
/// Yeni bir yöntem eklemek için yalnızca yeni bir ISplitStrategy sınıfı yazıp buraya eklemek yeterli.
/// </summary>
public class SplitStrategyFactory
{
    private readonly Dictionary<SplitMethod, ISplitStrategy> _strategies;

    public SplitStrategyFactory() : this(new ISplitStrategy[] { new EqualSplit(), new PercentageSplit(), new ItemizedSplit() })
    {
    }

    public SplitStrategyFactory(IEnumerable<ISplitStrategy> strategies)
    {
        _strategies = strategies.ToDictionary(s => s.Method);
    }

    public ISplitStrategy Get(SplitMethod method) =>
        _strategies.TryGetValue(method, out var strategy)
            ? strategy
            : throw new NotSupportedException($"{method} bölüşme yöntemi desteklenmiyor.");
}
