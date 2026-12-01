using System.ComponentModel;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Controls;

/// <summary>Dikey sütun grafiği (ör. aylara göre harcama). Son sütun "şimdiki dönem" olarak vurgulanır.</summary>
public class ColumnChart : ChartBase
{
    private readonly List<RectangleF> _columns = new();

    public ColumnChart() => Padding = new Padding(4, 10, 4, 4);

    /// <summary>Son sütun koyu, diğerleri açık renkte çizilsin mi?</summary>
    [DefaultValue(true)]
    public bool HighlightLast { get; set; } = true;

    protected override bool HasData => Items.Count > 0 && Items.Any(i => i.Value > 0);

    protected override void PaintChart(Graphics g, Rectangle area)
    {
        _columns.Clear();
        const int axisWidth = 40;
        const int labelHeight = 22;
        var plot = new Rectangle(area.X + axisWidth, area.Y + 16, area.Width - axisWidth, area.Height - labelHeight - 16);
        if (plot.Width <= 0 || plot.Height <= 0)
            return;

        var max = NiceMax(Items.Max(i => i.Value));

        // Yatay kılavuz çizgileri ve eksen değerleri
        using var gridPen = new Pen(Theme.Border) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot };
        for (var step = 0; step <= 4; step++)
        {
            var y = plot.Bottom - plot.Height * step / 4f;
            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
            Drawing.Text(g, Compact(max * step / 4), Theme.Small, Theme.TextMuted,
                new Rectangle(area.X, (int)y - 9, axisWidth - 6, 18), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        var slot = plot.Width / (float)Items.Count;
        var barWidth = Math.Min(44F, slot * 0.56F);
        for (var i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            var height = max == 0 ? 0 : (float)(item.Value / max) * plot.Height;
            var x = plot.Left + slot * i + (slot - barWidth) / 2;
            var bar = new RectangleF(x, plot.Bottom - height, barWidth, height);
            _columns.Add(new RectangleF(plot.Left + slot * i, plot.Top, slot, plot.Height));

            var isLast = i == Items.Count - 1;
            var color = item.Color ?? (HighlightLast && !isLast ? Theme.Soft(Theme.Primary, 110) : Theme.Primary);
            if (height > 0)
            {
                using var path = Drawing.RoundedRect(new RectangleF(bar.X, bar.Y, bar.Width, height + 6), 6);
                using var brush = new SolidBrush(color);
                g.SetClip(new RectangleF(bar.X, plot.Top - 20, bar.Width, plot.Height + 20));
                g.FillPath(brush, path);
                g.ResetClip();

                Drawing.Text(g, Compact(item.Value), Theme.SmallBold, Theme.Text,
                    new Rectangle((int)(plot.Left + slot * i), (int)bar.Y - 18, (int)slot, 16), TextFormatFlags.HorizontalCenter);
            }

            Drawing.Text(g, item.Label, isLast ? Theme.SmallBold : Theme.Small, isLast ? Theme.Text : Theme.TextMuted,
                new Rectangle((int)(plot.Left + slot * i), plot.Bottom + 4, (int)slot, labelHeight - 4), TextFormatFlags.HorizontalCenter);
        }
    }

    protected override int? HitTest(Point point)
    {
        var index = _columns.FindIndex(c => c.Contains(point));
        return index >= 0 ? index : null;
    }

    /// <summary>Eksenin üst değerini yuvarlak bir sayıya çeker (1940 → 2000).</summary>
    private static decimal NiceMax(decimal value)
    {
        if (value <= 0)
            return 1;
        var magnitude = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)value)));
        foreach (var factor in new[] { 1m, 2m, 2.5m, 5m, 10m })
            if (factor * magnitude >= value)
                return factor * magnitude;
        return 10 * magnitude;
    }
}
