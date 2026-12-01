using System.Drawing.Text;

namespace CoHome.WinUI.Common;

/// <summary>Uygulamanın renkleri, yazı tipleri ve simgeleri tek yerde; DevExpress'e geçince tema buradan yönetilecek.</summary>
public static class Theme
{
    // Ana renkler (çivit mavisi tonları)
    public static readonly Color Primary = Color.FromArgb(79, 70, 229);
    public static readonly Color PrimaryHover = Color.FromArgb(67, 56, 202);
    public static readonly Color PrimaryDark = Color.FromArgb(49, 46, 129);
    public static readonly Color PrimarySoft = Color.FromArgb(238, 242, 255);

    // Yan menü
    public static readonly Color Sidebar = Color.FromArgb(30, 27, 75);
    public static readonly Color SidebarHover = Color.FromArgb(49, 46, 109);
    public static readonly Color SidebarSelected = Color.FromArgb(79, 70, 229);
    public static readonly Color SidebarText = Color.FromArgb(199, 210, 254);

    // Yüzeyler ve yazılar
    public static readonly Color Background = Color.FromArgb(245, 246, 250);
    public static readonly Color Card = Color.White;
    public static readonly Color Border = Color.FromArgb(229, 231, 235);
    public static readonly Color Text = Color.FromArgb(17, 24, 39);
    public static readonly Color TextMuted = Color.FromArgb(107, 114, 128);
    public static readonly Color GridAlternate = Color.FromArgb(249, 250, 251);
    public static readonly Color GridSelection = Color.FromArgb(224, 231, 255);

    // Durum renkleri
    public static readonly Color Positive = Color.FromArgb(5, 150, 105);
    public static readonly Color Negative = Color.FromArgb(225, 29, 72);
    public static readonly Color Warning = Color.FromArgb(217, 119, 6);

    /// <summary>Kartlar ve grafik dilimleri için sırayla kullanılan renkler.</summary>
    public static readonly Color[] Accents =
    {
        Color.FromArgb(79, 70, 229),   // çivit
        Color.FromArgb(16, 185, 129),  // zümrüt
        Color.FromArgb(245, 158, 11),  // kehribar
        Color.FromArgb(236, 72, 153),  // pembe
        Color.FromArgb(14, 165, 233),  // gök mavisi
        Color.FromArgb(139, 92, 246),  // mor
        Color.FromArgb(100, 116, 139)  // gri
    };

    public static Color Accent(int index) => Accents[index % Accents.Length];

    /// <summary>Rengin açık (arka plan için) tonu.</summary>
    public static Color Soft(Color color, int alpha = 28) =>
        Color.FromArgb(255,
            255 - (255 - color.R) * alpha / 255,
            255 - (255 - color.G) * alpha / 255,
            255 - (255 - color.B) * alpha / 255);

    public static readonly Font Base = new("Segoe UI", 9.75F);
    public static readonly Font Bold = new("Segoe UI Semibold", 9.75F);
    public static readonly Font Small = new("Segoe UI", 8.5F);
    public static readonly Font SmallBold = new("Segoe UI Semibold", 8.5F);
    public static readonly Font Title = new("Segoe UI Semibold", 17F);
    public static readonly Font Section = new("Segoe UI Semibold", 11F);
    public static readonly Font Big = new("Segoe UI Semibold", 17F);
    public static readonly Font Menu = new("Segoe UI", 10.25F);

    /// <summary>
    /// Windows'un simge yazı tipi: Windows 11'de "Segoe Fluent Icons", Windows 10'da "Segoe MDL2 Assets".
    /// İkisinde de simgelerin kodları aynıdır.
    /// </summary>
    public static readonly string IconFontName = FindIconFont();

    public static Font IconFont(float size) => new(IconFontName, size);

    private static string FindIconFont()
    {
        using var fonts = new InstalledFontCollection();
        var names = fonts.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return names.Contains("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    }
}

/// <summary>Segoe MDL2 / Fluent simge kodları (menü ve kartlarda kullanılanlar).</summary>
public static class Icons
{
    public const string Home = "";
    public const string Card = "";
    public const string Swap = "";
    public const string Tasks = "";
    public const string Cart = "";
    public const string Message = "";
    public const string Chart = "";
    public const string Settings = "";
    public const string Power = "";
    public const string Bank = "";
    public const string Star = "";
    public const string Clock = "";
    public const string Package = "";
    public const string Sparkle = "";
}
