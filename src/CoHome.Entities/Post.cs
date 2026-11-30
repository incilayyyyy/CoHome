using CoHome.Entities.Common;
using CoHome.Entities.Enums;

namespace CoHome.Entities;

/// <summary>
/// Duyuru, arıza ve şikayetin ortak soyut taban sınıfı.
/// Veritabanında üçü tek "Posts" tablosunda tutulur (Table-Per-Hierarchy kalıtımı).
/// </summary>
public abstract class Post : BaseEntity, IHouseScoped
{
    public int HouseId { get; set; }
    public House? House { get; set; }

    public int AuthorUserId { get; set; }
    public User? AuthorUser { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public PostStatus Status { get; set; } = PostStatus.Open;

    public DateTime? ResolvedAt { get; set; }

    /// <summary>Arayüzde gösterilecek tür adı; her alt sınıf kendisi belirler.</summary>
    public abstract string DisplayType { get; }

    public virtual void Resolve(DateTime when)
    {
        Status = PostStatus.Resolved;
        ResolvedAt = when;
    }
}

public class Announcement : Post
{
    public override string DisplayType => "Duyuru";
}

public class MaintenanceRequest : Post
{
    public Priority Priority { get; set; } = Priority.Normal;

    public override string DisplayType => "Arıza";
}

public class Complaint : Post
{
    /// <summary>Şikayetin ilgili olduğu sakin (isteğe bağlı).</summary>
    public int? TargetUserId { get; set; }
    public User? TargetUser { get; set; }

    public ICollection<MediationResult> MediationResults { get; set; } = new List<MediationResult>();

    public override string DisplayType => "Şikayet";
}
