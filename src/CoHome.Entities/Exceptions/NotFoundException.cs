namespace CoHome.Entities.Exceptions;

/// <summary>
/// İstenen kayıt bulunamadığında fırlatılır.
/// </summary>
public class NotFoundException : CoHomeException
{
    public NotFoundException(string entityName, int id)
        : base($"{entityName} bulunamadı (Id: {id}).")
    {
    }

    public NotFoundException(string message) : base(message)
    {
    }
}
