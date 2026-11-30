using System.Net.Mail;
using CoHome.Entities.Exceptions;

namespace CoHome.Business.Validation;

/// <summary>
/// Servislerde sık kullanılan doğrulama kuralları. Kural bozulursa ValidationException fırlatılır.
/// </summary>
public static class Guard
{
    public static string NotEmpty(string? value, string fieldName, string displayName, int maxLength = int.MaxValue)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
            throw new ValidationException($"{displayName} boş bırakılamaz.", fieldName);

        if (trimmed.Length > maxLength)
            throw new ValidationException($"{displayName} en fazla {maxLength} karakter olabilir.", fieldName);

        return trimmed;
    }

    public static decimal Positive(decimal value, string fieldName, string displayName)
    {
        if (value <= 0)
            throw new ValidationException($"{displayName} sıfırdan büyük olmalıdır.", fieldName);

        return value;
    }

    public static string Email(string? value, string fieldName = "Email")
    {
        var email = NotEmpty(value, fieldName, "E-posta", 150).ToLowerInvariant();

        if (!MailAddress.TryCreate(email, out var parsed) || parsed.Address != email || !email.Contains('.'))
            throw new ValidationException("Geçerli bir e-posta adresi girin.", fieldName);

        return email;
    }

    /// <summary>Şifre en az 6 karakter olmalı, en az bir harf ve bir rakam içermeli.</summary>
    public static void Password(string? value, string fieldName = "Password")
    {
        if (string.IsNullOrEmpty(value) || value.Length < 6)
            throw new ValidationException("Şifre en az 6 karakter olmalıdır.", fieldName);

        if (!value.Any(char.IsLetter) || !value.Any(char.IsDigit))
            throw new ValidationException("Şifre en az bir harf ve bir rakam içermelidir.", fieldName);
    }
}
