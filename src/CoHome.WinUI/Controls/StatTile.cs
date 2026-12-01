using CoHome.WinUI.Common;

namespace CoHome.WinUI.Controls;

/// <summary>Ana sayfadaki özet kutucuğu: başlık, büyük değer, açıklama ve renkli simge.</summary>
public class StatTile : Control
{
    private static readonly Font IconFont = Theme.IconFont(15F);

    public StatTile(string title, string icon, Color accent)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                 | ControlStyles.ResizeRedraw, true);
        Title = title;
        Icon = icon;
        Accent = accent;
        Dock = DockStyle.Fill;
        Margin = new Padding(0, 0, 14, 0);
        MinimumSize = new Size(150, 104);
    }

    public string Title { get; }
    public string Icon { get; }
    public Color Accent { get; }
    public string Value { get; private set; } = "-";
    public string Note { get; private set; } = string.Empty;
    public Color? ValueColor { get; private set; }

    public void SetValue(string value, string note, Color? valueColor = null)
    {
        Value = value;
        Note = note;
        ValueColor = valueColor;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Drawing.Card(g, ClientRectangle, Parent?.BackColor ?? Theme.Background, Theme.Card, Theme.Border, 12);

        // Solda renkli şerit
        using (var stripe = Drawing.RoundedRect(new RectangleF(0.5F, 14, 4, Height - 28), 2))
        using (var stripeBrush = new SolidBrush(Accent))
            g.FillPath(stripeBrush, stripe);

        // Sağ üstte simge dairesi
        var circle = new Rectangle(Width - 54, 16, 38, 38);
        using (var circleBrush = new SolidBrush(Theme.Soft(Accent, 40)))
            g.FillEllipse(circleBrush, circle);
        Drawing.Text(g, Icon, IconFont, Accent, circle, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        var textWidth = Width - 18 - 62;
        Drawing.Text(g, Title, Theme.Base, Theme.TextMuted, new Rectangle(18, 14, textWidth, 22));
        Drawing.Text(g, Value, Theme.Big, ValueColor ?? Theme.Text, new Rectangle(16, 38, Width - 30, 36));
        Drawing.Text(g, Note, Theme.Small, Theme.TextMuted, new Rectangle(18, 76, Width - 30, 18));
    }
}
