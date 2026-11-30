namespace CoHome.Business.Security;

/// <summary>
/// Şifre özeti üretme ve doğrulama. Arayüz sayesinde testlerde ya da ileride başka bir algoritmayla değiştirilebilir.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string passwordHash);
}
