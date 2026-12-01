using CoHome.Business.Application;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Forms;

/// <summary>
/// Ekleme/düzenleme pencerelerinin ortak tabanı: etiket-alan satırları, Kaydet ve Vazgeç düğmeleri.
/// Alt sınıf <see cref="SaveAsync"/>'i yazar; hata olursa pencere açık kalır ve mesaj gösterilir.
/// </summary>
public class DialogBase : Form
{
    private readonly TableLayoutPanel _fields;
    private readonly Button _saveButton;

    public DialogBase(string title, int width = 460)
    {
        Text = title;
        Font = Theme.Base;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(0, 0, 16, 16);
        BackColor = Color.White;

        // Form içeriğe göre boyutlanır: alanlar ve düğmeler, otomatik boyutlanan tek sütunlu bir tabloda.
        _fields = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0)
        };
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, width - 140));

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(0, 12, 0, 0)
        };
        _saveButton = Ui.Button("Kaydet", async (_, _) => await OnSaveClickedAsync(), primary: true);
        var cancel = Ui.Button("Vazgeç", (_, _) => { DialogResult = DialogResult.Cancel; Close(); });
        buttons.Controls.Add(_saveButton);
        buttons.Controls.Add(cancel);

        var root = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Location = new Point(16, 16)
        };
        root.Controls.Add(_fields, 0, 0);
        root.Controls.Add(buttons, 0, 1);
        Controls.Add(root);
        AcceptButton = _saveButton;
        CancelButton = cancel;
    }

    protected static ServiceFactory Services => AppHost.Services;

    protected static int Me => AppHost.Session.RequireUserId();

    protected string SaveText
    {
        get => _saveButton.Text;
        set => _saveButton.Text = value;
    }

    /// <summary>Bir etiket-alan satırı ekler ve alanı döndürür.</summary>
    protected T AddField<T>(string label, T control) where T : Control
    {
        // Dock yerine Anchor: otomatik boyutlanan satır, kontrolün kendi yüksekliğini kullanır (çok satırlı kutular için).
        control.Dock = DockStyle.None;
        control.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        control.Margin = new Padding(3, 4, 3, 4);
        _fields.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
        _fields.Controls.Add(control);
        return control;
    }

    /// <summary>İki sütunu kaplayan bir satır (tablo, açıklama vb.).</summary>
    protected T AddWide<T>(T control, int height = 0) where T : Control
    {
        control.Dock = DockStyle.None;
        control.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        if (height > 0)
            control.Height = height;
        control.Margin = new Padding(3, 6, 3, 6);
        _fields.Controls.Add(control);
        _fields.SetColumnSpan(control, 2);
        return control;
    }

    protected static TextBox NewTextBox(string text = "", bool multiline = false) => new()
    {
        Text = text,
        Multiline = multiline,
        Height = multiline ? 80 : 26,
        ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None
    };

    protected static NumericUpDown NewNumber(decimal value, decimal min, decimal max, int decimals = 2) => new()
    {
        DecimalPlaces = decimals,
        Minimum = min,
        Maximum = max,
        Value = Math.Clamp(value, min, max),
        ThousandsSeparator = true,
        TextAlign = HorizontalAlignment.Right
    };

    protected static ComboBox NewCombo<T>(IEnumerable<T> items, Func<T, string> text, Func<T, object> value, object? selected = null)
    {
        var list = items.Select(i => new ComboItem(text(i), value(i))).ToList();
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = nameof(ComboItem.Text) };
        combo.Items.AddRange(list.Cast<object>().ToArray());
        var index = selected is null ? 0 : list.FindIndex(i => Equals(i.Value, selected));
        if (combo.Items.Count > 0)
            combo.SelectedIndex = Math.Max(0, index);
        return combo;
    }

    protected static T? ValueOf<T>(ComboBox combo) => combo.SelectedItem is ComboItem item ? (T)item.Value : default;

    protected static DateTimePicker NewDate(DateTime value) => new() { Format = DateTimePickerFormat.Short, Value = value };

    /// <summary>Kaydetme işlemi. Hata fırlatırsa pencere açık kalır.</summary>
    protected virtual Task SaveAsync() => Task.CompletedTask;

    private async Task OnSaveClickedAsync()
    {
        _saveButton.Enabled = false;
        UseWaitCursor = true;
        try
        {
            await SaveAsync();
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(this, ex);
        }
        finally
        {
            UseWaitCursor = false;
            _saveButton.Enabled = true;
        }
    }
}

/// <summary>ComboBox satırı: görünen metin + arkadaki değer.</summary>
public record ComboItem(string Text, object Value)
{
    public override string ToString() => Text;
}
