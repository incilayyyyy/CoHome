using System.Security.Cryptography;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;

namespace CoHome.Business.Security;

/// <summary>
/// Eve katılmak için kullanılan 6 karakterlik davet kodunu üretir.
/// Karıştırılabilecek karakterler (0/O, 1/I/L) kullanılmaz.
/// </summary>
public static class InviteCodeGenerator
{
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    public const int Length = 6;

    public static string Generate()
    {
        var chars = new char[Length];
        for (var i = 0; i < Length; i++)
            chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];

        return new string(chars);
    }

    /// <summary>Veritabanında başka bir evde kullanılmayan bir kod üretir.</summary>
    public static async Task<string> GenerateUniqueAsync(IRepository<House> houses)
    {
        string code;
        do
        {
            code = Generate();
        } while (await houses.AnyAsync(h => h.InviteCode == code));

        return code;
    }
}
