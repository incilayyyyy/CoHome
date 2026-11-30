namespace CoHome.Entities.Exceptions;

/// <summary>
/// Giriş başarısız olduğunda ya da kullanıcı yetkisi olmayan bir işlem yapmaya çalıştığında fırlatılır.
/// </summary>
public class AuthorizationException : CoHomeException
{
    public AuthorizationException(string message) : base(message)
    {
    }
}
