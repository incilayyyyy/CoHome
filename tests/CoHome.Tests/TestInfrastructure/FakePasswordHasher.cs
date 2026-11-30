using CoHome.Business.Security;

namespace CoHome.Tests.TestInfrastructure;

/// <summary>
/// Testleri hızlandırmak için BCrypt yerine kullanılan sahte hasher.
/// IPasswordHasher arayüzü sayesinde servis kodu değişmeden kullanılabilir.
/// </summary>
public class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => "hashed:" + password;

    public bool Verify(string password, string passwordHash) =>
        passwordHash == "hashed:" + password || new BCryptPasswordHasher().Verify(password, passwordHash);
}
