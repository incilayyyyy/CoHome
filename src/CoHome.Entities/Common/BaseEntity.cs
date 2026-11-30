namespace CoHome.Entities.Common;

/// <summary>
/// Tüm varlıkların ortak taban sınıfı. Her tabloda Id ve CreatedAt bulunur.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
