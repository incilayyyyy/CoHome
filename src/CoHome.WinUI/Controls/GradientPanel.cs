using System.ComponentModel;
using System.Drawing.Drawing2D;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Controls;

/// <summary>Arka planı iki renk arasında geçişli panel. Üzerindeki saydam etiketler geçişi gösterir.</summary>
public class GradientPanel : Panel
{
    public GradientPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    [DefaultValue(typeof(Color), "30, 27, 75")]
    public Color StartColor { get; set; } = Theme.Sidebar;

    [DefaultValue(typeof(Color), "79, 70, 229")]
    public Color EndColor { get; set; } = Theme.Primary;

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (Width <= 0 || Height <= 0)
            return;
        using var brush = new LinearGradientBrush(ClientRectangle, StartColor, EndColor, 60F);
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }
}
