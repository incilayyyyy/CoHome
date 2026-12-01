namespace CoHome.Business.Distribution;

/// <summary>
/// Haftalık görevleri sakinlere dağıtan algoritma (Strategy deseni).
/// Akıllı dağıtım sihirbazında kullanıcı stratejiyi seçebilir.
/// </summary>
public interface ITaskDistributionStrategy
{
    /// <summary>Arayüzde gösterilecek ad.</summary>
    string Name { get; }

    DistributionResult Distribute(DistributionInput input);
}
