namespace CoHome.AI.Mediation;

/// <summary>Şikayet ve görev kayıtlarından tarafsız bir özet ve uygulanabilir öneri üretir.</summary>
public interface IMediator
{
    Task<MediationOutcome> MediateAsync(MediationInput input, CancellationToken cancellationToken = default);
}
