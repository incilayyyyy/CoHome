namespace CoHome.Entities.Exceptions;

/// <summary>
/// Girilen veri kurallara uymadığında fırlatılır (boş başlık, eksi tutar, aynı e-posta gibi).
/// </summary>
public class ValidationException : CoHomeException
{
    /// <summary>Hatanın ilgili olduğu alan; formda o alanı işaretlemek için kullanılabilir.</summary>
    public string? FieldName { get; }

    public ValidationException(string message, string? fieldName = null) : base(message)
    {
        FieldName = fieldName;
    }
}
