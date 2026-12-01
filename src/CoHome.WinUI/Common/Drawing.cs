using System.Drawing.Drawing2D;

namespace CoHome.WinUI.Common;

/// <summary>Yuvarlak köşeli şekiller gibi tekrar eden GDI+ çizim yardımcıları.</summary>
public static class Drawing
{
    public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        var d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        if (d <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>
    /// Kart zemini: beyaz, yuvarlak köşeli, ince çerçeveli. Köşelerin dışı üst kontrolün rengiyle boyanır,
    /// böylece kart gri zeminin üzerinde yuvarlak görünür.
    /// </summary>
    public static void Card(Graphics g, Rectangle bounds, Color outside, Color fill, Color border, int radius = 10)
    {
        Smooth(g);
        var rect = new RectangleF(bounds.X + 0.5F, bounds.Y + 0.5F, bounds.Width - 1.5F, bounds.Height - 1.5F);
        using var path = RoundedRect(rect, radius);
        using (var outsideRegion = new Region(bounds))
        {
            outsideRegion.Exclude(path);
            using var outsideBrush = new SolidBrush(outside);
            g.FillRegion(outsideBrush, outsideRegion);
        }
        using (var fillBrush = new SolidBrush(fill))
            g.FillPath(fillBrush, path);
        using var pen = new Pen(border);
        g.DrawPath(pen, path);
    }

    public static void Smooth(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
    }

    /// <summary>Metni verilen kutunun içine (taşarsa "…" ile) çizer.</summary>
    public static void Text(Graphics g, string text, Font font, Color color, Rectangle bounds,
        TextFormatFlags align = TextFormatFlags.Left | TextFormatFlags.VerticalCenter) =>
        TextRenderer.DrawText(g, text, font, bounds, color,
            align | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

    /// <summary>İçinde baş harfler olan renkli daire (kullanıcı simgesi).</summary>
    public static void Avatar(Graphics g, Rectangle bounds, string fullName, Color color)
    {
        using var brush = new SolidBrush(color);
        g.FillEllipse(brush, bounds);
        using var font = new Font("Segoe UI Semibold", bounds.Height * 0.36F, GraphicsUnit.Pixel);
        TextRenderer.DrawText(g, Initials(fullName), font, bounds, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    public static string Initials(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpper(Format.Turkish),
            _ => (parts[0][..1] + parts[^1][..1]).ToUpper(Format.Turkish)
        };
    }

    /// <summary>Aynı isim her zaman aynı rengi alsın diye isimden renk seçer.</summary>
    public static Color ColorFor(string name)
    {
        var hash = 0;
        foreach (var c in name)
            hash = unchecked(hash * 31 + c);
        return Theme.Accent(Math.Abs(hash % (Theme.Accents.Length - 1)));
    }
}
