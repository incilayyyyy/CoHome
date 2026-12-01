using System.ComponentModel;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Controls;

/// <summary>Grafikte bir değer: etiket, sayı ve (isteğe bağlı) renk.</summary>
public record ChartItem(string Label, decimal Value, Color? Color = null);

/// <summary>
/// GDI+ ile çizilen grafiklerin taban sınıfı. Veri yoksa açıklama yazısı gösterir, fare ile üzerine gelinen
/// parçanın bilgisini ipucu (tooltip) olarak verir. Alt sınıflar yalnızca çizimi ve isabet testini yazar.
/// DevExpress'e geçince yerini ChartControl alacak; ekranlar yalnızca <see cref="SetItems"/> kullanır.
/// </summary>
public abstract class ChartBase : Control
{
    private readonly ToolTip _toolTip = new() { InitialDelay = 150, ReshowDelay = 50 };
    private string? _lastTip;

    protected ChartBase()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                 | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Card;
        Font = Theme.Small;
        Dock = DockStyle.Fill;
    }

    protected IReadOnlyList<ChartItem> Items { get; private set; } = Array.Empty<ChartItem>();

    /// <summary>Veri yokken ortada görünen yazı.</summary>
    [DefaultValue("Gösterilecek veri yok.")]
    public string EmptyText { get; set; } = "Gösterilecek veri yok.";

    /// <summary>Değerlerin ipucunda nasıl yazılacağı (varsayılan: para).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<decimal, string> ValueFormat { get; set; } = Format.Money;

    protected virtual bool HasData => Items.Any(i => i.Value > 0);

    public void SetItems(IEnumerable<ChartItem> items)
    {
        Items = items.ToList();
        Invalidate();
    }

    /// <summary>i. öğenin rengi: kendi rengi varsa o, yoksa tema sırası.</summary>
    protected Color ColorOf(int index) => Items[index].Color ?? Theme.Accent(index);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Drawing.Smooth(g);
        var area = new Rectangle(Padding.Left, Padding.Top,
            Math.Max(0, Width - Padding.Horizontal), Math.Max(0, Height - Padding.Vertical));

        if (!HasData)
        {
            // Birden çok satır olabilir, bu yüzden tek satır çizen yardımcı kullanılmaz
            TextRenderer.DrawText(g, EmptyText, Theme.Base, area, Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }

        PaintChart(g, area);
    }

    /// <summary>Grafiği verilen alana çizer.</summary>
    protected abstract void PaintChart(Graphics g, Rectangle area);

    /// <summary>Farenin altındaki öğenin sırası (yoksa null). Çizim sırasında saklanan alanlardan bulunur.</summary>
    protected abstract int? HitTest(Point point);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HasData ? HitTest(e.Location) : null;
        var tip = index is int i && i < Items.Count ? $"{Items[i].Label}: {ValueFormat(Items[i].Value)}" : null;
        if (tip == _lastTip)
            return;
        _lastTip = tip;
        if (tip is null)
            _toolTip.Hide(this);
        else
            _toolTip.Show(tip, this, e.X + 14, e.Y + 14);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _lastTip = null;
        _toolTip.Hide(this);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _toolTip.Dispose();
        base.Dispose(disposing);
    }

    /// <summary>Eksen etiketleri için kısa sayı: 1.250 → "1,3 B".</summary>
    protected static string Compact(decimal value) =>
        value >= 1000 ? $"{(value / 1000m).ToString("0.#", Format.Turkish)} B" : value.ToString("0", Format.Turkish);
}
