namespace CoHome.WinUI.Common;

/// <summary>Uygulamanın renkleri ve yazı tipleri tek yerde; DevExpress'e geçince tema buradan yönetilecek.</summary>
public static class Theme
{
    public static readonly Color Primary = Color.FromArgb(46, 94, 140);
    public static readonly Color PrimaryDark = Color.FromArgb(31, 64, 97);
    public static readonly Color Sidebar = Color.FromArgb(30, 41, 59);
    public static readonly Color SidebarHover = Color.FromArgb(51, 65, 85);
    public static readonly Color SidebarSelected = Color.FromArgb(46, 94, 140);
    public static readonly Color Background = Color.FromArgb(244, 246, 249);
    public static readonly Color Card = Color.White;
    public static readonly Color Border = Color.FromArgb(209, 213, 219);
    public static readonly Color TextMuted = Color.FromArgb(107, 114, 128);
    public static readonly Color Positive = Color.FromArgb(21, 128, 61);
    public static readonly Color Negative = Color.FromArgb(185, 28, 28);
    public static readonly Color Warning = Color.FromArgb(180, 83, 9);

    public static readonly Font Base = new("Segoe UI", 9.75F);
    public static readonly Font Bold = new("Segoe UI", 9.75F, FontStyle.Bold);
    public static readonly Font Small = new("Segoe UI", 8.5F);
    public static readonly Font Title = new("Segoe UI Semibold", 16F);
    public static readonly Font Section = new("Segoe UI Semibold", 11.5F);
    public static readonly Font Big = new("Segoe UI Semibold", 18F);
}
