using CoHome.WinUI.Common;

namespace CoHome.WinUI.Controls;

/// <summary>
/// Kişi başına 0-100 arası skoru yatay çubuklarla gösterir. Çubuğun rengi skora göre değişir:
/// 80 ve üstü yeşil, 60-80 turuncu, altı kırmızı.
/// </summary>
public class ScoreBarChart : ChartBase
{
    private readonly List<Rectangle> _rows = new();

    public ScoreBarChart()
    {
        Padding = new Padding(4, 6, 8, 6);
        ValueFormat = v => $"{Format.Number(v)} / 100";
    }

    protected override bool HasData => Items.Count > 0;

    public static Color ColorForScore(decimal score) =>
        score >= 80 ? Theme.Positive : score >= 60 ? Theme.Warning : Theme.Negative;

    protected override void PaintChart(Graphics g, Rectangle area)
    {
        _rows.Clear();
        var rowHeight = Math.Clamp(area.Height / Math.Max(1, Items.Count), 30, 46);
        var y = area.Y + Math.Max(0, (area.Height - rowHeight * Items.Count) / 2);
        const int avatar = 26;
        const int nameWidth = 110;
        const int valueWidth = 48;

        foreach (var item in Items)
        {
            var row = new Rectangle(area.X, y, area.Width, rowHeight);
            _rows.Add(row);
            var mid = y + rowHeight / 2;

            Drawing.Avatar(g, new Rectangle(row.X, mid - avatar / 2, avatar, avatar), item.Label, Drawing.ColorFor(item.Label));
            Drawing.Text(g, item.Label.Split(' ')[0], Theme.Base, Theme.Text, new Rectangle(row.X + avatar + 8, y, nameWidth - avatar - 8, rowHeight));

            var track = new RectangleF(row.X + nameWidth, mid - 5, Math.Max(10, row.Width - nameWidth - valueWidth - 8), 10);
            using (var trackPath = Drawing.RoundedRect(track, 5))
            using (var trackBrush = new SolidBrush(Color.FromArgb(241, 245, 249)))
                g.FillPath(trackBrush, trackPath);

            var score = Math.Clamp(item.Value, 0, 100);
            if (score > 0)
            {
                var fill = new RectangleF(track.X, track.Y, Math.Max(10, track.Width * (float)(score / 100m)), track.Height);
                using var fillPath = Drawing.RoundedRect(fill, 5);
                using var fillBrush = new SolidBrush(item.Color ?? ColorForScore(score));
                g.FillPath(fillBrush, fillPath);
            }

            Drawing.Text(g, Format.Number(Math.Round(item.Value, 1)), Theme.Bold, item.Color ?? ColorForScore(score),
                new Rectangle(row.Right - valueWidth, y, valueWidth, rowHeight), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            y += rowHeight;
        }
    }

    protected override int? HitTest(Point point)
    {
        var index = _rows.FindIndex(r => r.Contains(point));
        return index >= 0 ? index : null;
    }
}
