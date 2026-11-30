using CoHome.Entities.Common;
using CoHome.Entities.Enums;

namespace CoHome.Entities;

/// <summary>
/// Sakinin müsait olmadığı dönem (sınav haftası, seyahat, yoğun gün).
/// Akıllı görev dağıtımı bu kayıtlara bakar.
/// </summary>
public class Availability : BaseEntity
{
    public int UserId { get; set; }
    public User? User { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public AvailabilityType Type { get; set; }

    public string? Note { get; set; }

    /// <summary>Verilen gün bu dönemin içinde mi?</summary>
    public bool Covers(DateTime day) => day.Date >= StartDate.Date && day.Date <= EndDate.Date;
}
