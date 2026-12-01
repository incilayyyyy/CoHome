using CoHome.Entities.Exceptions;

namespace CoHome.AI.Core;

/// <summary>
/// Yapay zeka servisine ulaşılamadığında ya da yanıt anlaşılamadığında fırlatılır.
/// Arayüz bu durumda kullanıcıyı elle girişe yönlendirir; uygulama çalışmaya devam eder.
/// </summary>
public class AiServiceException : CoHomeException
{
    public AiServiceException(string message) : base(message)
    {
    }

    public AiServiceException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
