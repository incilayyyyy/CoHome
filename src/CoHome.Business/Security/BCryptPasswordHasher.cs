namespace CoHome.Business.Security;

/// <summary>
/// BCrypt ile şifre özeti. Her özet rastgele bir "tuz" içerir; aynı şifre iki kez farklı özet üretir.
/// </summary>
public class BCryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 11;

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(passwordHash))
            return false;

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            // Veritabanındaki özet bozuksa giriş reddedilir.
            return false;
        }
    }
}
