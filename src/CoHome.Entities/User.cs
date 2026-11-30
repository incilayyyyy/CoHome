using CoHome.Entities.Common;
using CoHome.Entities.Enums;

namespace CoHome.Entities;

/// <summary>
/// Evde yaşayan ve uygulamaya giriş yapan kişi (sakin).
/// Sakin silinmez; geçmiş giderler bozulmasın diye IsActive = false yapılır.
/// </summary>
public class User : BaseEntity, IHouseScoped
{
    public int HouseId { get; set; }
    public House? House { get; set; }

    public int? RoomId { get; set; }
    public Room? Room { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    /// <summary>Şifrenin kendisi değil, BCrypt ile üretilmiş özeti tutulur.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Resident;

    public string? Phone { get; set; }

    public DateTime JoinedAt { get; set; } = DateTime.Now;

    public bool IsActive { get; set; } = true;

    public bool IsAdmin => Role == UserRole.HouseAdmin;

    public ICollection<Availability> Availabilities { get; set; } = new List<Availability>();

    public ICollection<TaskAssignment> TaskAssignments { get; set; } = new List<TaskAssignment>();
}
