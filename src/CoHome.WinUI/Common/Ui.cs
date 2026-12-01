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
        ForeColor = Theme.PrimaryDark,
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
        ForeColor = muted ? Theme.TextMuted : Color.Black,
        Margin = new Padding(3, 6, 3, 3)
    };

    public static Button Button(string text, EventHandler onClick, bool primary = false)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(90, 32),
            Padding = new Padding(8, 2, 8, 2),
            Margin = new Padding(0, 0, 8, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Theme.Primary : Color.White,
            ForeColor = primary ? Color.White : Theme.PrimaryDark,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderColor = primary ? Theme.Primary : Theme.Border;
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
            BorderStyle = BorderStyle.FixedSingle,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            EnableHeadersVisualStyles = false,
            GridColor = Theme.Border,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 243, 248);
        grid.ColumnHeadersDefaultCellStyle.Font = Theme.Bold;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(2, 4, 2, 4);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(214, 228, 242);
        grid.DefaultCellStyle.SelectionForeColor = Color.Black;
        grid.RowTemplate.Height = 28;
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

    /// <summary>Başlık + içerik: kart görünümlü bir kutu.</summary>
    public static Panel Card(string title, Control content)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Card,
            Padding = new Padding(12, 8, 12, 12),
            Margin = new Padding(0, 0, 12, 12)
        };
        var header = new Label { Text = title, Font = Theme.Section, ForeColor = Theme.PrimaryDark, Dock = DockStyle.Top, Height = 30 };
        content.Dock = DockStyle.Fill;
        card.Controls.Add(content);
        card.Controls.Add(header);
        card.Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, card.ClientRectangle, Theme.Border, ButtonBorderStyle.Solid);
        return card;
    }

    public static void Info(IWin32Window? owner, string message) =>
        MessageBox.Show(owner, message, "CoHome", MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Warn(IWin32Window? owner, string message) =>
        MessageBox.Show(owner, message, "CoHome", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static bool Confirm(IWin32Window? owner, string message) =>
        MessageBox.Show(owner, message, "CoHome", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
