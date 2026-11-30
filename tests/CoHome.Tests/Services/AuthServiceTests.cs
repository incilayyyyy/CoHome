using CoHome.Business.Models;
using CoHome.Business.Services;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using CoHome.Tests.TestInfrastructure;

namespace CoHome.Tests.Services;

public class AuthServiceTests : IDisposable
{
    private readonly TestDatabase _db = new();

    private AuthService CreateService() => new(_db.CreateUnitOfWork(), new FakePasswordHasher());

    [Fact]
    public async Task Login_WithDemoAccount_Succeeds()
    {
        var user = await CreateService().LoginAsync("  AYSE@cohome.demo ", "Demo123!");

        Assert.Equal("Ayşe Yılmaz", user.FullName);
        Assert.True(user.IsAdmin);
    }

    [Theory]
    [InlineData("ayse@cohome.demo", "yanlis-sifre")]
    [InlineData("olmayan@cohome.demo", "Demo123!")]
    public async Task Login_WrongCredentials_ThrowsSameMessage(string email, string password)
    {
        var ex = await Assert.ThrowsAsync<AuthorizationException>(() => CreateService().LoginAsync(email, password));

        Assert.Equal("E-posta veya şifre hatalı.", ex.Message);
    }

    [Fact]
    public async Task Register_WithNewHouse_BecomesAdminWithInviteCode()
    {
        var user = await CreateService().RegisterAsync(new RegisterRequest
        {
            FullName = "Elif Şahin",
            Email = "elif@ornek.com",
            Password = "Elif2026",
            HouseName = "Yıldız Evi"
        });

        Assert.Equal(UserRole.HouseAdmin, user.Role);
        Assert.NotEqual(1, user.HouseId);

        using var context = _db.CreateContext();
        var house = context.Houses.Single(h => h.Id == user.HouseId);
        Assert.Equal(6, house.InviteCode.Length);
    }

    [Fact]
    public async Task Register_WithInviteCode_JoinsExistingHouseAsResident()
    {
        var user = await CreateService().RegisterAsync(new RegisterRequest
        {
            FullName = "Mert Öz",
            Email = "mert@ornek.com",
            Password = "Mert2026",
            InviteCode = "moda26"
        });

        Assert.Equal(1, user.HouseId);
        Assert.Equal(UserRole.Resident, user.Role);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Throws()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() => CreateService().RegisterAsync(new RegisterRequest
        {
            FullName = "Başka Ayşe",
            Email = "Ayse@Cohome.Demo",
            Password = "Sifre123",
            InviteCode = "MODA26"
        }));

        Assert.Equal("Email", ex.FieldName);
    }

    [Theory]
    [InlineData("kisa1")]
    [InlineData("sadeceharf")]
    [InlineData("12345678")]
    public async Task Register_WeakPassword_Throws(string password)
    {
        await Assert.ThrowsAsync<ValidationException>(() => CreateService().RegisterAsync(new RegisterRequest
        {
            FullName = "Test Kişi",
            Email = "test@ornek.com",
            Password = password,
            InviteCode = "MODA26"
        }));
    }

    [Fact]
    public async Task Register_InvalidInviteCode_Throws()
    {
        await Assert.ThrowsAsync<ValidationException>(() => CreateService().RegisterAsync(new RegisterRequest
        {
            FullName = "Test Kişi",
            Email = "test@ornek.com",
            Password = "Sifre123",
            InviteCode = "XXXXXX"
        }));
    }

    [Fact]
    public async Task ChangePassword_ThenLoginWithNewPassword()
    {
        await CreateService().ChangePasswordAsync(TestDatabase.Burak, "Demo123!", "YeniSifre1");

        var user = await CreateService().LoginAsync("burak@cohome.demo", "YeniSifre1");
        Assert.Equal(TestDatabase.Burak, user.Id);
    }

    public void Dispose() => _db.Dispose();
}
