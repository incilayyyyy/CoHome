using CoHome.Entities;
using CoHome.Entities.Enums;

namespace CoHome.Business.Application;

/// <summary>
/// Giriş yapmış kullanıcının bilgileri. Ekranlar "işlemi kim yapıyor" bilgisini buradan alır,
/// böylece her servise doğru kullanıcı Id'si gönderilir.
/// </summary>
public class UserSession
{
    public int UserId { get; private set; }

    public int HouseId { get; private set; }

    public string FullName { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public bool IsSignedIn => UserId > 0;

    public bool IsAdmin => IsSignedIn && Role == UserRole.HouseAdmin;

    /// <summary>Giriş ya da çıkış yapıldığında tetiklenir (ör. ana pencere menüleri yenilensin).</summary>
    public event EventHandler? Changed;

    public void SignIn(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (user.Id <= 0)
            throw new ArgumentException("Kaydedilmemiş bir kullanıcıyla oturum açılamaz.", nameof(user));

        UserId = user.Id;
        HouseId = user.HouseId;
        FullName = user.FullName;
        Email = user.Email;
        Role = user.Role;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Kullanıcı kendi rolünü ya da adını değiştirdiğinde oturumdaki bilgiyi günceller.</summary>
    public void Refresh(User user)
    {
        if (user.Id != UserId)
            throw new InvalidOperationException("Oturum başka bir kullanıcıya ait.");
        SignIn(user);
    }

    public void SignOut()
    {
        UserId = 0;
        HouseId = 0;
        FullName = string.Empty;
        Email = string.Empty;
        Role = default;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Oturum yoksa hata fırlatır; servis çağrılarından önce kullanılır.</summary>
    public int RequireUserId() =>
        IsSignedIn ? UserId : throw new InvalidOperationException("Önce giriş yapmalısınız.");
}
