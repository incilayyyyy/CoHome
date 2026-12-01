using System.ComponentModel;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Controls;

/// <summary>Halka grafik ve yanında açıklama listesi (ör. harcamaların kategorilere dağılımı).</summary>
public class DonutChart : ChartBase
{
    private readonly List<(float Start, float Sweep)> _slices = new();
    private readonly List<Rectangle> _legendRows = new();
    private RectangleF _ring;

    public DonutChart() => Padding = new Padding(4, 6, 4, 6);

    /// <summary>Halkanın ortasındaki alt yazı.</summary>
    [DefaultValue("toplam")]
    public string CenterCaption { get; set; } = "toplam";

    protected override void PaintChart(Graphics g, Rectangle area)
    {
        _slices.Clear();
        _legendRows.Clear();
        var total = Items.Sum(i => i.Value);

        var size = Math.Min(area.Height, (int)(area.Width * 0.46));
        _ring = new RectangleF(area.X + 6, area.Y + (area.Height - size) / 2f, size, size);
        var thickness = Math.Max(14F, size * 0.17F);

        float start = -90;
        using (var pen = new Pen(Color.Empty, thickness))
        {
            var inner = RectangleF.Inflate(_ring, -thickness / 2, -thickness / 2);
            for (var i = 0; i < Items.Count; i++)
            {
                var sweep = (float)(Items[i].Value / total * 360m);
                _slices.Add((start, sweep));
                if (sweep > 0)
                {
                    pen.Color = ColorOf(i);
                    // Dilimler arasında ince boşluk kalsın
                    g.DrawArc(pen, inner, start, Math.Max(0.5F, sweep - (Items.Count > 1 ? 1.5F : 0)));
                }
                start += sweep;
            }
        }

        // Ortadaki toplam
        var center = Rectangle.Round(RectangleF.Inflate(_ring, -thickness, -thickness));
        Drawing.Text(g, Format.Money(total).Replace(",00", ""), Theme.Section, Theme.Text,
            new Rectangle(center.X, center.Y + center.Height / 2 - 20, center.Width, 22), TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom);
        Drawing.Text(g, CenterCaption, Theme.Small, Theme.TextMuted,
            new Rectangle(center.X, center.Y + center.Height / 2 + 2, center.Width, 18), TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);

        // Açıklama listesi
        var legendX = (int)_ring.Right + 18;
        var legendWidth = area.Right - legendX;
        const int rowHeight = 26;
        var rows = Math.Min(Items.Count, Math.Max(1, area.Height / rowHeight));
        var y = area.Y + (area.Height - rows * rowHeight) / 2;
        for (var i = 0; i < rows; i++)
        {
            var row = new Rectangle(legendX, y, legendWidth, rowHeight);
            _legendRows.Add(row);
            using (var brush = new SolidBrush(ColorOf(i)))
                g.FillEllipse(brush, row.X, row.Y + rowHeight / 2 - 5, 10, 10);
            var percent = total == 0 ? 0 : Items[i].Value / total * 100m;
            Drawing.Text(g, $"%{Format.Number(Math.Round(percent))}", Theme.SmallBold, Theme.Text,
                new Rectangle(row.Right - 44, row.Y, 44, rowHeight), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            Drawing.Text(g, Items[i].Label, Theme.Small, Theme.Text, new Rectangle(row.X + 16, row.Y, row.Width - 64, rowHeight));
            y += rowHeight;
        }
    }

    protected override int? HitTest(Point point)
    {
        var legend = _legendRows.FindIndex(r => r.Contains(point));
        if (legend >= 0)
            return legend;

        var cx = _ring.X + _ring.Width / 2;
        var cy = _ring.Y + _ring.Height / 2;
        var dx = point.X - cx;
        var dy = point.Y - cy;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance > _ring.Width / 2 || distance < _ring.Width / 2 * 0.6)
            return null;

        var angle = (float)(Math.Atan2(dy, dx) * 180 / Math.PI);
        for (var i = 0; i < _slices.Count; i++)
        {
            var (start, sweep) = _slices[i];
            var relative = ((angle - start) % 360 + 360) % 360;
            if (relative <= sweep)
                return i;
        }
        return null;
    }
}
