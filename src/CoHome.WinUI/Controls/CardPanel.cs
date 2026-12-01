using System.ComponentModel;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Controls;

/// <summary>Yuvarlak köşeli beyaz kart; içine başka kontroller konur.</summary>
public class CardPanel : Panel
{
    public CardPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Theme.Card;
    }

    [DefaultValue(12)]
    public int Radius { get; set; } = 12;

    protected override void OnPaint(PaintEventArgs e)
    {
        Drawing.Card(e.Graphics, ClientRectangle, Parent?.BackColor ?? Theme.Background, BackColor, Theme.Border, Radius);
        base.OnPaint(e);
    }
}
