using System.ComponentModel;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Controls;

/// <summary>
/// Yuvarlak köşeli düğme. Ana işlemler (Primary) dolu renkli, diğerleri beyaz çerçeveli çizilir;
/// fare üzerine gelince ve basılınca renk değişir.
/// </summary>
public class ModernButton : Button
{
    private bool _hover;
    private bool _pressed;

    public ModernButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        Font = Theme.Bold;
    }

    /// <summary>Dolu renkli (ana işlem) düğme mi?</summary>
    [DefaultValue(false)]
    public bool Primary { get; set; }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Background);
        Drawing.Smooth(g);

        Color fill, border, text;
        if (!Enabled)
        {
            fill = Color.FromArgb(243, 244, 246);
            border = Theme.Border;
            text = Color.FromArgb(156, 163, 175);
        }
        else if (Primary)
        {
            fill = _pressed ? Theme.PrimaryDark : _hover ? Theme.PrimaryHover : Theme.Primary;
            border = fill;
            text = Color.White;
        }
        else
        {
            fill = _pressed ? Theme.GridSelection : _hover ? Theme.PrimarySoft : Color.White;
            border = _hover ? Theme.Primary : Color.FromArgb(209, 213, 219);
            text = Theme.PrimaryDark;
        }

        var rect = new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F);
        using (var path = Drawing.RoundedRect(rect, 8))
        {
            using var brush = new SolidBrush(fill);
            g.FillPath(brush, path);
            using var pen = new Pen(border, Focused && ShowFocusCues ? 2F : 1F);
            g.DrawPath(pen, path);
        }

        TextRenderer.DrawText(g, Text, Font, ClientRectangle, text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}
