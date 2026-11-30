using CoHome.Business.Security;

namespace CoHome.Tests.Security;

public class PasswordHasherTests
{
    private readonly BCryptPasswordHasher _hasher = new();

    [Fact]
    public void Hash_ThenVerify_Succeeds()
    {
        var hash = _hasher.Hash("Gizli123");

        Assert.NotEqual("Gizli123", hash);
        Assert.True(_hasher.Verify("Gizli123", hash));
        Assert.False(_hasher.Verify("gizli123", hash));
    }

    [Fact]
    public void Hash_SamePasswordTwice_ProducesDifferentHashes()
    {
        Assert.NotEqual(_hasher.Hash("Gizli123"), _hasher.Hash("Gizli123"));
    }

    [Fact]
    public void DemoSeedHash_MatchesDemoPassword()
    {
        // DemoDataSeeder'daki sabit özet "Demo123!" şifresine ait olmalı.
        const string seedHash = "$2a$11$FjYAtQsNcK4Wct9euus73.hmq3UVaO6vogXNg9WgHPSIfo0YVR1YK";

        Assert.True(_hasher.Verify("Demo123!", seedHash));
    }

    [Fact]
    public void Verify_CorruptHash_ReturnsFalse()
    {
        Assert.False(_hasher.Verify("Demo123!", "bozuk-ozet"));
    }

    [Fact]
    public void InviteCode_HasSixUnambiguousCharacters()
    {
        var code = InviteCodeGenerator.Generate();

        Assert.Equal(6, code.Length);
        Assert.DoesNotContain(code, c => "0O1IL".Contains(c));
    }
}
