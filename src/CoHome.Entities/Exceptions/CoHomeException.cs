namespace CoHome.Entities.Exceptions;

/// <summary>
/// Uygulamanın kendi hatalarının taban sınıfı. Mesajlar kullanıcıya gösterilebilecek Türkçe metinlerdir.
/// Arayüz bu türü yakalayıp mesaj kutusunda gösterir; beklenmeyen hatalar ayrıca ele alınır.
/// </summary>
public class CoHomeException : Exception
{
    public CoHomeException(string message) : base(message)
    {
    }

    public CoHomeException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
