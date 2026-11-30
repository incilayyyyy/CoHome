using CoHome.Entities.Enums;

namespace CoHome.Business.Splitting;

/// <summary>
/// Bir giderin sakinler arasında nasıl bölüneceğini hesaplar (Strategy deseni).
/// Gider servisi hangi yöntem seçilirse seçilsin aynı Calculate() metodunu çağırır.
/// </summary>
public interface ISplitStrategy
{
    SplitMethod Method { get; }

    /// <summary>Her sakinin payını döndürür (UserId → tutar). Payların toplamı her zaman gider tutarına eşittir.</summary>
    Dictionary<int, decimal> Calculate(SplitRequest request);
}
