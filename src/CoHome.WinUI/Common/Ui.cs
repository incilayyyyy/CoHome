using CoHome.WinUI.Controls;

namespace CoHome.WinUI.Common;

/// <summary>
/// Ekranlarda tekrar eden kontrolleri aynı görünümle üreten yardımcılar.
/// Tüm modüller bu metotları kullandığı için DevExpress'e geçişte değişiklik çoğunlukla burada yapılır.
/// </summary>
public static class Ui
{
    public static Label Title(string text) => new()
    {
        Text = text,
        Font = Theme.Title,
        AutoSize = true,
        ForeColor = Theme.Text,
        Margin = new Padding(0, 0, 0, 8)
    };

    public static Label Section(string text) => new()
    {
        Text = text,
        Font = Theme.Section,
        AutoSize = true,
        ForeColor = Theme.PrimaryDark,
        Margin = new Padding(0, 8, 0, 4)
    };

    public static Label Text(string text, bool muted = false) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = muted ? Theme.TextMuted : Theme.Text,
        Margin = new Padding(3, 6, 3, 3)
    };

    public static Button Button(string text, EventHandler onClick, bool primary = false)
    {
        var button = new ModernButton
        {
            Text = text,
            Primary = primary,
            AutoSize = true,
            MinimumSize = new Size(96, 36),
            Padding = new Padding(12, 2, 12, 2),
            Margin = new Padding(0, 0, 8, 6)
        };
        button.Click += onClick;
        return button;
    }

    public static FlowLayoutPanel Toolbar() => new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        WrapContents = true,
        Padding = new Padding(0, 0, 0, 4)
    };

    /// <summary>Salt okunur, satır seçimli tablo. Sütunlar <see cref="AddColumn"/> ile eklenir.</summary>
    public static DataGridView Grid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            BackgroundColor = Theme.Card,
            BorderStyle = BorderStyle.None,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 38,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            EnableHeadersVisualStyles = false,
            GridColor = Color.FromArgb(241, 243, 246),
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Card;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.TextMuted;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Card;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.TextMuted;
        grid.ColumnHeadersDefaultCellStyle.Font = Theme.SmallBold;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
        grid.DefaultCellStyle.ForeColor = Theme.Text;
        grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
        grid.DefaultCellStyle.SelectionBackColor = Theme.GridSelection;
        grid.DefaultCellStyle.SelectionForeColor = Theme.Text;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Theme.GridAlternate;
        grid.RowTemplate.Height = 36;

        // Başlığın altına ince bir çizgi
        grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex != -1 || e.Graphics is null)
                return;
            e.Paint(e.CellBounds, DataGridViewPaintParts.All);
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
            e.Handled = true;
        };
        return grid;
    }

    public static DataGridViewTextBoxColumn AddColumn(DataGridView grid, string header, string property,
        float weight = 100, DataGridViewContentAlignment align = DataGridViewContentAlignment.MiddleLeft)
    {
        var column = new DataGridViewTextBoxColumn
        {
            HeaderText = header,
            DataPropertyName = property,
            FillWeight = weight,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        column.DefaultCellStyle.Alignment = align;
        grid.Columns.Add(column);
        return column;
    }

    public static DataGridViewTextBoxColumn AddMoneyColumn(DataGridView grid, string header, string property, float weight = 80) =>
        AddColumn(grid, header, property, weight, DataGridViewContentAlignment.MiddleRight);

    /// <summary>Tabloya satırları bağlar; seçili satırın konumu korunur.</summary>
    public static void Bind<T>(DataGridView grid, IEnumerable<T> rows)
    {
        var selected = grid.CurrentRow?.Index ?? 0;
        grid.DataSource = rows.ToList();
        if (grid.Rows.Count > 0 && selected > 0)
        {
            try
            {
                var index = Math.Min(selected, grid.Rows.Count - 1);
                grid.CurrentCell = grid.Rows[index].Cells.Cast<DataGridViewCell>().First(c => c.Visible);
            }
            catch (InvalidOperationException)
            {
                // Tablo henüz ekranda değilse seçim korunamaz; ilk satır seçili kalır.
            }
        }
    }

    /// <summary>Seçili satırın verisi (yoksa null).</summary>
    public static T? Selected<T>(DataGridView grid) where T : class => grid.CurrentRow?.DataBoundItem as T;

    /// <summary>Başlık + içerik: yuvarlak köşeli kart görünümlü bir kutu.</summary>
    public static CardPanel Card(string title, Control content, string? subtitle = null)
    {
        var card = new CardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16, 12, 16, 14),
            Margin = new Padding(0, 0, 14, 14)
        };
        var header = new Panel { Dock = DockStyle.Top, Height = subtitle is null ? 34 : 48, BackColor = Theme.Card };
        header.Controls.Add(new Label
        {
            Text = title, Font = Theme.Section, ForeColor = Theme.Text, AutoSize = false,
            Location = new Point(0, 2), Size = new Size(2000, 24), BackColor = Theme.Card
        });
        if (subtitle is not null)
            header.Controls.Add(new Label
            {
                Text = subtitle, Font = Theme.Small, ForeColor = Theme.TextMuted, AutoSize = false,
                Location = new Point(0, 26), Size = new Size(2000, 18), BackColor = Theme.Card
            });
        content.Dock = DockStyle.Fill;
        card.Controls.Add(content);
        card.Controls.Add(header);
        return card;
    }

    /// <summary>Yazının arkasında açık renkli, yuvarlak bir etiket (ör. "Gecikti", "Demo modu").</summary>
    public static Label Pill(string text, Color color)
    {
        var pill = new Label
        {
            Text = text, AutoSize = true, Font = Theme.SmallBold, ForeColor = color,
            Padding = new Padding(10, 4, 10, 4), BackColor = Color.Transparent
        };
        pill.Paint += (_, e) =>
        {
            // Yazıyı yeniden çizmeden önce zemini boya
            Drawing.Smooth(e.Graphics);
            e.Graphics.Clear(pill.Parent?.BackColor ?? Theme.Card);
            using var path = Drawing.RoundedRect(new RectangleF(0, 0, pill.Width - 1, pill.Height - 1), pill.Height / 2f);
            using var brush = new SolidBrush(Theme.Soft(color, 36));
            e.Graphics.FillPath(brush, path);
            TextRenderer.DrawText(e.Graphics, pill.Text, pill.Font, pill.ClientRectangle, pill.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        return pill;
    }

    public static void Info(IWin32Window? owner, string message) =>
        MessageBox.Show(owner, message, "CoHome", MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Warn(IWin32Window? owner, string message) =>
        MessageBox.Show(owner, message, "CoHome", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static bool Confirm(IWin32Window? owner, string message) =>
        MessageBox.Show(owner, message, "CoHome", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
