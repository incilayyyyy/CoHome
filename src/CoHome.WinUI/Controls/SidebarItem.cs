using System.ComponentModel;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Controls;

/// <summary>Yan menüde simgeli bir satır. Seçili satır renkli bir zeminle vurgulanır.</summary>
public class SidebarItem : Control
{
    private bool _hover;
    private bool _selected;
    private static readonly Font IconFont = Theme.IconFont(13F);
    private static readonly Font SelectedFont = new("Segoe UI Semibold", 10.25F);

    public SidebarItem(string icon, string text)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                 | ControlStyles.ResizeRedraw, true);
        Icon = icon;
        Text = text;
        Height = 44;
        Margin = new Padding(12, 2, 12, 2);
        Cursor = Cursors.Hand;
        Font = Theme.Menu;
        BackColor = Theme.Sidebar;
    }

    public string Icon { get; }

    [DefaultValue(false)]
    public bool Selected
    {
        get => _selected;
        set { _selected = value; Invalidate(); }
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Drawing.Smooth(g);

        if (_selected || _hover)
        {
            using var path = Drawing.RoundedRect(new RectangleF(0, 2, Width - 1, Height - 5), 10);
            using var brush = new SolidBrush(_selected ? Theme.SidebarSelected : Theme.SidebarHover);
            g.FillPath(brush, path);
        }

        var color = _selected ? Color.White : Theme.SidebarText;
        Drawing.Text(g, Icon, IconFont, color, new Rectangle(14, 0, 24, Height),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        Drawing.Text(g, Text, _selected ? SelectedFont : Font, color, new Rectangle(48, 0, Width - 52, Height));
    }
}
