using CoHome.AI.Receipts;
using CoHome.Business.Models;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Forms;

/// <summary>
/// Fişten gider: 1) fotoğraf seçilir, 2) yapay zeka kalemleri okur, 3) kullanıcı düzeltir ve onaylar.
/// Yapay zekaya ulaşılamazsa kalemler elle de girilebilir.
/// </summary>
public class ReceiptForm : Form
{
    private readonly PictureBox _picture = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(241, 245, 249) };
    private readonly Button _pickButton;
    private readonly Button _readButton;
    private readonly Button _confirmButton;
    private readonly Button _rejectButton;
    private readonly TextBox _title = new() { Width = 260 };
    private readonly DateTimePicker _date = new() { Format = DateTimePickerFormat.Short, Width = 130, MaxDate = DateTime.Today };
    private readonly ComboBox _category = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly DataGridView _items = ExpenseEditForm.EditableGrid();
    private readonly Label _status = new() { Dock = DockStyle.Bottom, Height = 64, ForeColor = Theme.TextMuted, Padding = new Padding(0, 6, 0, 0) };

    private List<User> _residents = new();
    private List<ExpenseCategory> _categories = new();
    private List<InventoryItem> _inventory = new();
    private byte[]? _image;
    private string _mimeType = "image/jpeg";
    private int? _receiptId;

    public ReceiptForm()
    {
        Text = "Fişten gider";
        Font = Theme.Base;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1080, 680);
        MinimumSize = new Size(900, 560);
        ShowInTaskbar = false;
        BackColor = Color.White;
        Padding = new Padding(16);

        _pickButton = Ui.Button("1) Fiş fotoğrafı seç", (_, _) => PickImage(), primary: true);
        _readButton = Ui.Button("2) Yapay zekaya okut", async (_, _) => await ReadAsync(), primary: true);
        _confirmButton = Ui.Button("3) Onayla ve gider oluştur", async (_, _) => await ConfirmAsync(), primary: true);
        _rejectButton = Ui.Button("Fişi reddet", async (_, _) => await RejectAsync());
        _readButton.Enabled = false;
        _rejectButton.Enabled = false;

        var left = new Panel { Dock = DockStyle.Left, Width = 360, Padding = new Padding(0, 0, 16, 0) };
        var leftBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        leftBar.Controls.Add(_pickButton);
        leftBar.Controls.Add(_readButton);
        left.Controls.Add(_picture);
        left.Controls.Add(leftBar);

        var header = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        header.Controls.Add(Ui.Text("Başlık"));
        header.Controls.Add(_title);
        header.Controls.Add(Ui.Text("Tarih"));
        header.Controls.Add(_date);
        header.Controls.Add(Ui.Text("Kategori"));
        header.Controls.Add(_category);

        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        footer.Controls.Add(_confirmButton);
        footer.Controls.Add(_rejectButton);

        var right = new Panel { Dock = DockStyle.Fill };
        right.Controls.Add(_items);
        right.Controls.Add(Ui.Section("Kalemler (düzeltebilirsiniz)"));
        right.Controls.Add(header);
        right.Controls.Add(_status);
        right.Controls.Add(footer);
        right.Controls.SetChildIndex(_items, 0);

        Controls.Add(right);
        Controls.Add(left);

        _status.Text = "Fiş fotoğrafını seçip yapay zekaya okutun. Kalemleri kontrol edip onaylayınca kalem bazlı gider oluşur.";
    }

    private static int Me => AppHost.Session.RequireUserId();

    public async Task<bool> InitializeAsync()
    {
        try
        {
            await using var scope = AppHost.Services.CreateScope();
            _categories = await scope.Expenses.GetCategoriesAsync(Me);
            _residents = await scope.House.GetResidentsAsync(Me);
            _inventory = await scope.Inventory.GetInventoryAsync(Me);
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(Owner, ex);
            return false;
        }

        _category.Items.AddRange(_categories.Select(c => (object)new ComboItem(c.Name, c.Id)).ToArray());
        if (_category.Items.Count > 0)
            _category.SelectedIndex = 0;

        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kalem", FillWeight = 150 });
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Adet", FillWeight = 40 });
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Birim fiyat", FillWeight = 60 });
        _items.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Ortak", FillWeight = 40 });
        var owner = new DataGridViewComboBoxColumn { HeaderText = "Kişisel ise kimin", FillWeight = 100, DisplayMember = nameof(ComboItem.Text), ValueMember = nameof(ComboItem.Value) };
        owner.DataSource = _residents.Select(r => new ComboItem(r.FullName, r.Id)).ToList();
        _items.Columns.Add(owner);
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Yapay zekanın gerekçesi", ReadOnly = true, FillWeight = 140 });
        // Kalem evdeki bir stok ürünüyse seçilir; onaylanınca stok artar ve listede bekleyen karşılığı "alındı" olur.
        var stock = new DataGridViewComboBoxColumn { HeaderText = "Stoğa ekle", FillWeight = 90, DisplayMember = nameof(ComboItem.Text), ValueMember = nameof(ComboItem.Value) };
        var stockOptions = new List<ComboItem> { new("-", 0) };
        stockOptions.AddRange(_inventory.Select(i => new ComboItem(i.Name, i.Id)));
        stock.DataSource = stockOptions;
        _items.Columns.Add(stock);
        _items.DefaultValuesNeeded += (_, e) => { e.Row.Cells[1].Value = "1"; e.Row.Cells[3].Value = true; e.Row.Cells[6].Value = 0; };
        return true;
    }

    private void PickImage()
    {
        using var dialog = new OpenFileDialog { Filter = "Fiş fotoğrafı (*.jpg;*.jpeg;*.png;*.webp)|*.jpg;*.jpeg;*.png;*.webp", Title = "Fiş fotoğrafı seçin" };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        var info = new FileInfo(dialog.FileName);
        if (info.Length > 8 * 1024 * 1024)
        {
            Ui.Warn(this, "Fotoğraf 8 MB'tan büyük olamaz.");
            return;
        }

        _image = File.ReadAllBytes(dialog.FileName);
        _mimeType = info.Extension.ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        using var stream = new MemoryStream(_image);
        _picture.Image?.Dispose();
        try
        {
            _picture.Image = Image.FromStream(stream);
        }
        catch (ArgumentException)
        {
            _picture.Image = null;   // webp gibi önizlenemeyen biçimler yine de okutulabilir
        }

        _readButton.Enabled = true;
        _status.Text = "Fotoğraf seçildi. \"Yapay zekaya okut\" düğmesine basın.";
    }

    private async Task ReadAsync()
    {
        if (_image is null)
            return;

        _readButton.Enabled = false;
        UseWaitCursor = true;
        _status.Text = "Yapay zeka fişi okuyor, bu birkaç saniye sürebilir...";
        try
        {
            await using var scope = AppHost.Services.CreateScope();
            var (receipt, result) = await scope.Receipts.ReadAsync(Me, _image, _mimeType);
            _receiptId = receipt.Id;
            _rejectButton.Enabled = true;
            Fill(result);
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(this, ex);
            _status.Text = "Fiş okunamadı. Kalemleri tabloya elle girip onaylayabilirsiniz.";
        }
        finally
        {
            UseWaitCursor = false;
            _readButton.Enabled = true;
        }
    }

    private void Fill(ReceiptReadResult result)
    {
        _title.Text = string.IsNullOrWhiteSpace(result.StoreName) ? "Market alışverişi" : result.StoreName;
        if (result.Date is DateTime date && date <= DateTime.Today)
            _date.Value = date;

        // Kalemlerde en sık önerilen kategori seçilir.
        var suggested = result.Items.GroupBy(i => i.SuggestedCategory).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key;
        var match = _category.Items.Cast<ComboItem>().FirstOrDefault(c => string.Equals(c.Text, suggested, StringComparison.CurrentCultureIgnoreCase));
        if (match is not null)
            _category.SelectedItem = match;

        _items.Rows.Clear();
        foreach (var line in result.Items)
        {
            var index = _items.Rows.Add(line.Name, Format.Number(line.Quantity), line.UnitPrice.ToString("0.00", Format.Turkish),
                line.IsShared, null!, line.Reason ?? string.Empty);
            if (!line.IsShared)
                _items.Rows[index].Cells[4].Value = AppHost.Session.UserId;
            var stockMatch = _inventory.FirstOrDefault(i => string.Equals(i.Name, line.MatchedInventoryName, StringComparison.CurrentCultureIgnoreCase));
            _items.Rows[index].Cells[6].Value = stockMatch?.Id ?? 0;
        }

        var lines = new List<string>
        {
            $"Okuyan: {result.ModelName}. Fiş toplamı {Format.Money(result.Total)}, kalemler toplamı {Format.Money(result.ItemsTotal)}."
        };
        lines.AddRange(result.Warnings.Select(w => "Uyarı: " + w));
        _status.Text = string.Join("\n", lines);
        _status.ForeColor = result.Warnings.Count > 0 ? Theme.Warning : Theme.TextMuted;
    }

    private async Task ConfirmAsync()
    {
        _confirmButton.Enabled = false;
        UseWaitCursor = true;
        try
        {
            var items = ExpenseEditForm.ReadItems(_items);
            var categoryId = _category.SelectedItem is ComboItem c ? (int)c.Value : 0;
            await using var scope = AppHost.Services.CreateScope();

            if (_receiptId is int receiptId)
            {
                await scope.Receipts.ConfirmAsync(Me, receiptId, new ConfirmReceiptRequest
                {
                    Title = _title.Text,
                    CategoryId = categoryId,
                    Date = _date.Value.Date,
                    ParticipantIds = _residents.Select(r => r.Id).ToList(),
                    Items = items,
                    InventoryIncrements = ReadInventoryIncrements()
                });
            }
            else
            {
                // Fiş okutulmadan elle girildiyse normal kalem bazlı gider oluşturulur.
                await scope.Expenses.CreateExpenseAsync(Me, new CreateExpenseRequest
                {
                    Title = _title.Text,
                    CategoryId = categoryId,
                    Date = _date.Value.Date,
                    PaidByUserId = Me,
                    SplitMethod = SplitMethod.Itemized,
                    ParticipantIds = _residents.Select(r => r.Id).ToList(),
                    Items = items,
                    TotalAmount = items.Sum(i => i.Quantity * i.UnitPrice)
                });
            }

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
            _confirmButton.Enabled = true;
        }
    }

    /// <summary>"Stoğa ekle" sütununda ürün seçilen kalemlerin adetleri (stok ürünü → artış).</summary>
    private Dictionary<int, decimal> ReadInventoryIncrements()
    {
        var increments = new Dictionary<int, decimal>();
        foreach (DataGridViewRow row in _items.Rows)
        {
            if (row.IsNewRow || row.Cells[6].Value is not int inventoryId || inventoryId == 0)
                continue;
            var quantity = ExpenseEditForm.ParseDecimal(row.Cells[1].Value, "Adet");
            increments[inventoryId] = increments.GetValueOrDefault(inventoryId) + quantity;
        }
        return increments;
    }

    private async Task RejectAsync()
    {
        if (_receiptId is not int receiptId || !Ui.Confirm(this, "Fiş reddedilsin mi? Gider oluşturulmaz."))
            return;
        try
        {
            await using var scope = AppHost.Services.CreateScope();
            await scope.Receipts.RejectAsync(Me, receiptId);
            DialogResult = DialogResult.Cancel;
            Close();
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(this, ex);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _picture.Image?.Dispose();
        base.OnFormClosed(e);
    }
}
