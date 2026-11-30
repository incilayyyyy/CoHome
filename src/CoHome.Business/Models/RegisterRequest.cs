namespace CoHome.Business.Models;

/// <summary>
/// Kayıt formundan gelen bilgiler. Kullanıcı ya yeni bir ev kurar (HouseName dolu)
/// ya da davet koduyla var olan bir eve katılır (InviteCode dolu).
/// </summary>
public class RegisterRequest
{
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string? Phone { get; set; }

    /// <summary>Yeni ev kurulacaksa evin adı.</summary>
    public string? HouseName { get; set; }

    public string? HouseAddress { get; set; }

    /// <summary>Var olan eve katılınacaksa davet kodu.</summary>
    public string? InviteCode { get; set; }

    public bool CreatesNewHouse => !string.IsNullOrWhiteSpace(HouseName);
}
