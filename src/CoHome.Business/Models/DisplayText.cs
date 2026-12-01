using CoHome.Entities.Enums;

namespace CoHome.Business.Models;

/// <summary>Enum değerlerinin arayüzde ve raporda gösterilecek Türkçe karşılıkları.</summary>
public static class DisplayText
{
    public static string Of(PostStatus status) => status switch
    {
        PostStatus.Open => "Açık",
        PostStatus.InProgress => "İlgileniliyor",
        PostStatus.Resolved => "Çözüldü",
        _ => status.ToString()
    };

    public static string Of(AssignmentStatus status) => status switch
    {
        AssignmentStatus.Planned => "Planlandı",
        AssignmentStatus.Done => "Zamanında yapıldı",
        AssignmentStatus.Late => "Geç yapıldı",
        AssignmentStatus.Skipped => "Atlandı",
        _ => status.ToString()
    };

    public static string Of(UserRole role) => role switch
    {
        UserRole.HouseAdmin => "Ev yöneticisi",
        UserRole.Resident => "Sakin",
        _ => role.ToString()
    };

    public static string Of(SplitMethod method) => method switch
    {
        SplitMethod.Equal => "Eşit",
        SplitMethod.Percentage => "Yüzde",
        SplitMethod.Itemized => "Kalem bazlı",
        _ => method.ToString()
    };

    public static string Of(Priority priority) => priority switch
    {
        Priority.Low => "Düşük",
        Priority.Normal => "Normal",
        Priority.High => "Yüksek",
        Priority.Urgent => "Acil",
        _ => priority.ToString()
    };

    private static readonly string[] MonthNames =
    {
        "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
        "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
    };

    /// <summary>Grafik etiketleri için kısa ay adı, örn. "Kas".</summary>
    public static string ShortMonthName(int month) =>
        month is >= 1 and <= 12 ? MonthNames[month - 1][..3] : month.ToString();

    /// <summary>Örn. "Kasım 2026".</summary>
    public static string MonthName(int year, int month) =>
        month is >= 1 and <= 12 ? $"{MonthNames[month - 1]} {year}" : $"{month}/{year}";
}
