using CoHome.Business.Models;
using CoHome.Business.Security;
using CoHome.Business.Validation;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;

namespace CoHome.Business.Services;

/// <summary>
/// Kayıt olma, giriş yapma ve şifre değiştirme.
/// </summary>
public class AuthService : ServiceBase
{
    private const string LoginFailedMessage = "E-posta veya şifre hatalı.";

    private readonly IPasswordHasher _passwordHasher;
    private readonly Func<DateTime> _now;

    public AuthService(IUnitOfWork unitOfWork, IPasswordHasher passwordHasher, Func<DateTime>? now = null)
        : base(unitOfWork)
    {
        _passwordHasher = passwordHasher;
        _now = now ?? (() => DateTime.Now);
    }

    public async Task<User> LoginAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            throw new ValidationException("E-posta ve şifre girilmelidir.");

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await UnitOfWork.Repository<User>().FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        // Kullanıcı yoksa da şifre yanlışsa da aynı mesaj verilir; böylece hangi e-postaların kayıtlı olduğu anlaşılmaz.
        if (user is null || !_passwordHasher.Verify(password, user.PasswordHash))
            throw new AuthorizationException(LoginFailedMessage);

        if (!user.IsActive)
            throw new AuthorizationException("Bu hesap ev yöneticisi tarafından pasife alınmış.");

        return user;
    }

    public async Task<User> RegisterAsync(RegisterRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var fullName = Guard.NotEmpty(request.FullName, nameof(request.FullName), "Ad soyad", 100);
        var email = Guard.Email(request.Email, nameof(request.Email));
        Guard.Password(request.Password, nameof(request.Password));

        var users = UnitOfWork.Repository<User>();
        if (await users.AnyAsync(u => u.Email == email))
            throw new ValidationException("Bu e-posta adresiyle zaten bir hesap var.", nameof(request.Email));

        var user = new User
        {
            FullName = fullName,
            Email = email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            JoinedAt = _now(),
            IsActive = true
        };

        if (request.CreatesNewHouse)
        {
            // Evi kuran kişi ev yöneticisi olur.
            user.House = new House
            {
                Name = Guard.NotEmpty(request.HouseName, nameof(request.HouseName), "Ev adı", 100),
                Address = string.IsNullOrWhiteSpace(request.HouseAddress) ? null : request.HouseAddress.Trim(),
                InviteCode = await InviteCodeGenerator.GenerateUniqueAsync(UnitOfWork.Repository<House>())
            };
            user.Role = UserRole.HouseAdmin;
        }
        else
        {
            var code = Guard.NotEmpty(request.InviteCode, nameof(request.InviteCode), "Davet kodu").ToUpperInvariant();
            var house = await UnitOfWork.Repository<House>().FirstOrDefaultAsync(h => h.InviteCode == code)
                        ?? throw new ValidationException("Davet kodu geçersiz.", nameof(request.InviteCode));

            user.HouseId = house.Id;
            user.Role = UserRole.Resident;
        }

        users.Add(user);
        await UnitOfWork.SaveChangesAsync();
        return user;
    }

    public async Task ChangePasswordAsync(int userId, string currentPassword, string newPassword)
    {
        var user = await GetActiveUserAsync(userId);

        if (!_passwordHasher.Verify(currentPassword, user.PasswordHash))
            throw new AuthorizationException("Mevcut şifre hatalı.");

        Guard.Password(newPassword, nameof(newPassword));

        user.PasswordHash = _passwordHasher.Hash(newPassword);
        await UnitOfWork.SaveChangesAsync();
    }
}
