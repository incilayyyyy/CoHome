using System.Globalization;
using CoHome.Business.Models;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Forms;

/// <summary>
/// Yeni gider: eşit, yüzdelik ya da kalem bazlı bölüşüm. Seçilen yönteme göre ilgili alan gösterilir;
/// bölüşüm hesabı iş katmanındaki strateji sınıflarında yapılır.
/// </summary>
public class ExpenseEditForm : DialogBase
{
    private readonly TextBox _title = NewTextBox();
    private readonly NumericUpDown _amount = NewNumber(0, 0, 1_000_000);
    private readonly DateTimePicker _date = NewDate(DateTime.Today);
    private ComboBox _category = new();
    private ComboBox _payer = new();
    private readonly ComboBox _method = NewCombo(
        new[] { SplitMethod.Equal, SplitMethod.Percentage, SplitMethod.Itemized }, DisplayText.Of, m => m);

    private readonly CheckedListBox _participants = new() { CheckOnClick = true, Height = 110 };
    private readonly DataGridView _percentages = EditableGrid();
    private readonly DataGridView _items = EditableGrid();
    private readonly Label _hint = new() { AutoSize = true, ForeColor = Theme.TextMuted, Font = Theme.Small, MaximumSize = new Size(440, 0) };

    private List<User> _residents = new();

    public ExpenseEditForm() : base("Yeni gider", 560)
    {
        _date.MaxDate = DateTime.Today;
    }

    /// <summary>Kategori ve sakin listelerini yükler. Hata olursa false döner ve pencere açılmaz.</summary>
    public async Task<bool> InitializeAsync()
    {
        try
        {
            await using var scope = Services.CreateScope();
            var categories = await scope.Expenses.GetCategoriesAsync(Me);
            _residents = await scope.House.GetResidentsAsync(Me);
            BuildFields(categories);
            return true;
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(Owner, ex);
            return false;
        }
    }

    private void BuildFields(List<ExpenseCategory> categories)
    {
        AddField("Açıklama", _title);
        AddField("Tutar (TL)", _amount);
        AddField("Tarih", _date);
        _category = AddField("Kategori", NewCombo(categories, c => c.Name, c => c.Id));
        _payer = AddField("Ödeyen", NewCombo(_residents, u => u.FullName, u => u.Id, AppHost.Session.UserId));
        _payer.Enabled = AppHost.Session.IsAdmin;   // sakinler yalnızca kendi ödediklerini girer
        AddField("Bölüşüm", _method);

        foreach (var resident in _residents)
            _participants.Items.Add(new ComboItem(resident.FullName, resident.Id), true);
        AddWide(_participants, 110);

        _percentages.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sakin", ReadOnly = true, FillWeight = 160 });
        _percentages.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Yüzde (%)", FillWeight = 60 });
        var equalShare = _residents.Count == 0 ? 0 : Math.Round(100m / _residents.Count, 2);
        foreach (var resident in _residents)
            _percentages.Rows[_percentages.Rows.Add(resident.FullName, equalShare.ToString("0.##", Format.Turkish))].Tag = resident.Id;
        _percentages.AllowUserToAddRows = false;
        AddWide(_percentages, 150);

        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kalem", FillWeight = 150 });
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Adet", FillWeight = 45 });
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Birim fiyat", FillWeight = 65 });
        _items.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Ortak", FillWeight = 40 });
        var owner = new DataGridViewComboBoxColumn { HeaderText = "Kişisel ise kimin", FillWeight = 100, DisplayMember = nameof(ComboItem.Text), ValueMember = nameof(ComboItem.Value) };
        owner.DataSource = _residents.Select(r => new ComboItem(r.FullName, r.Id)).ToList();
        _items.Columns.Add(owner);
        _items.DefaultValuesNeeded += (_, e) =>
        {
            e.Row.Cells[1].Value = "1";
            e.Row.Cells[3].Value = true;
        };
        AddWide(_items, 170);

        AddWide(_hint);
        _method.SelectedIndexChanged += (_, _) => UpdateMethodVisibility();
        UpdateMethodVisibility();
    }

    private void UpdateMethodVisibility()
    {
        var method = ValueOf<SplitMethod>(_method);
        _participants.Visible = method == SplitMethod.Equal;
        _percentages.Visible = method == SplitMethod.Percentage;
        _items.Visible = method == SplitMethod.Itemized;
        _amount.Enabled = method != SplitMethod.Itemized;
        _hint.Text = method switch
        {
            SplitMethod.Equal => "Tutar işaretli kişiler arasında eşit bölünür; kuruş farkı ilk kişilere dağıtılır.",
            SplitMethod.Percentage => "Yüzdelerin toplamı 100 olmalıdır.",
            _ => "Ortak kalemler herkese eşit, kişisel kalemler yalnızca sahibine yazılır. Toplam kalemlerden hesaplanır."
        };
    }

    protected override async Task SaveAsync()
    {
        var method = ValueOf<SplitMethod>(_method);
        var request = new CreateExpenseRequest
        {
            Title = _title.Text,
            TotalAmount = _amount.Value,
            Date = _date.Value.Date,
            CategoryId = ValueOf<int>(_category),
            PaidByUserId = ValueOf<int>(_payer),
            SplitMethod = method
        };

        switch (method)
        {
            case SplitMethod.Equal:
                request.ParticipantIds = _participants.CheckedItems.Cast<ComboItem>().Select(i => (int)i.Value).ToList();
                break;
            case SplitMethod.Percentage:
                foreach (DataGridViewRow row in _percentages.Rows)
                    request.Percentages[(int)row.Tag!] = ParseDecimal(row.Cells[1].Value, "Yüzde");
                break;
            case SplitMethod.Itemized:
                request.Items = ReadItems(_items);
                request.ParticipantIds = _residents.Select(r => r.Id).ToList();
                request.TotalAmount = request.Items.Sum(i => i.Quantity * i.UnitPrice);
                break;
        }

        await using var scope = Services.CreateScope();
        await scope.Expenses.CreateExpenseAsync(Me, request);
    }

    /// <summary>Kalem tablosunu okur (fiş penceresi de kullanır).</summary>
    internal static List<ExpenseItemInput> ReadItems(DataGridView grid)
    {
        var items = new List<ExpenseItemInput>();
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.IsNewRow || string.IsNullOrWhiteSpace(row.Cells[0].Value?.ToString()))
                continue;

            var shared = row.Cells[3].Value is true;
            var owner = row.Cells[4].Value is int id ? id : (int?)null;
            if (!shared && owner is null)
                throw new ValidationException($"\"{row.Cells[0].Value}\" kişisel bir kalem; kime ait olduğunu seçin.");

            items.Add(new ExpenseItemInput
            {
                Name = row.Cells[0].Value!.ToString()!.Trim(),
                Quantity = ParseDecimal(row.Cells[1].Value, "Adet"),
                UnitPrice = ParseDecimal(row.Cells[2].Value, "Birim fiyat"),
                IsShared = shared,
                OwnerUserId = shared ? null : owner
            });
        }

        if (items.Count == 0)
            throw new ValidationException("En az bir kalem girin.");
        return items;
    }

    internal static decimal ParseDecimal(object? value, string field)
    {
        var text = value?.ToString()?.Trim().Replace(" ", "") ?? string.Empty;
        if (decimal.TryParse(text, NumberStyles.Number, Format.Turkish, out var result)
            || decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out result))
            return result;
        throw new ValidationException($"{field} alanına geçerli bir sayı girin: \"{text}\"");
    }

    internal static DataGridView EditableGrid()
    {
        var grid = Ui.Grid();
        grid.ReadOnly = false;
        grid.AllowUserToAddRows = true;
        grid.AllowUserToDeleteRows = true;
        grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
        grid.EditMode = DataGridViewEditMode.EditOnEnter;
        grid.Dock = DockStyle.Fill;
        grid.DataError += (_, e) => e.ThrowException = false;
        return grid;
    }
}
