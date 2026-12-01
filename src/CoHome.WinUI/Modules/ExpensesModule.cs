using CoHome.Business.Models;
using CoHome.Entities;
using CoHome.WinUI.Common;
using CoHome.WinUI.Forms;

namespace CoHome.WinUI.Modules;

/// <summary>Giderler: aylık liste, yeni gider, fişten gider, ayrıntı ve silme.</summary>
public class ExpensesModule : ModuleBase
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly DateTimePicker _month = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "MMMM yyyy", ShowUpDown = true, Width = 150 };
    private readonly Label _total = new() { AutoSize = true, Font = Theme.Bold, Margin = new Padding(16, 8, 3, 3) };

    public override string Title => "Giderler";

    public ExpensesModule()
    {
        Ui.AddColumn(_grid, "Tarih", nameof(ExpenseRow.Date), 60);
        Ui.AddColumn(_grid, "Açıklama", nameof(ExpenseRow.Title), 170);
        Ui.AddColumn(_grid, "Kategori", nameof(ExpenseRow.Category), 70);
        Ui.AddColumn(_grid, "Ödeyen", nameof(ExpenseRow.PaidBy), 90);
        Ui.AddColumn(_grid, "Bölüşüm", nameof(ExpenseRow.Split), 60);
        Ui.AddMoneyColumn(_grid, "Tutar", nameof(ExpenseRow.Amount));
        _grid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await ShowDetailAsync(); };

        var toolbar = BuildLayout(_grid);
        toolbar.Controls.Add(Ui.Button("Yeni gider", async (_, _) => await AddAsync(), primary: true));
        toolbar.Controls.Add(Ui.Button("Fişten gider (yapay zeka)", async (_, _) => await FromReceiptAsync(), primary: true));
        toolbar.Controls.Add(Ui.Button("Ayrıntı", async (_, _) => await ShowDetailAsync()));
        toolbar.Controls.Add(Ui.Button("Sil", async (_, _) => await DeleteAsync()));
        toolbar.Controls.Add(Ui.Text("Ay:"));
        toolbar.Controls.Add(_month);
        toolbar.Controls.Add(_total);

        _month.Value = DateTime.Today;
        _month.ValueChanged += async (_, _) => await ReloadAsync();
    }

    protected override async Task LoadDataAsync()
    {
        var from = new DateTime(_month.Value.Year, _month.Value.Month, 1);
        var to = from.AddMonths(1).AddTicks(-1);

        await using var scope = Services.CreateScope();
        var expenses = await scope.Expenses.GetExpensesAsync(Me, from, to);

        Ui.Bind(_grid, expenses.Select(e => new ExpenseRow(e.Id, Format.Date(e.Date), e.Title, e.Category?.Name ?? "-",
            e.PaidByUser?.FullName ?? "-", DisplayText.Of(e.SplitMethod), Format.Money(e.TotalAmount), e.PaidByUserId)));
        _total.Text = $"Toplam: {Format.Money(expenses.Sum(e => e.TotalAmount))}  ({expenses.Count} gider)";
    }

    private async Task AddAsync()
    {
        using var dialog = new ExpenseEditForm();
        if (await dialog.InitializeAsync() && dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await ReloadAsync();
    }

    private async Task FromReceiptAsync()
    {
        using var dialog = new ReceiptForm();
        if (await dialog.InitializeAsync() && dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await ReloadAsync();
    }

    private async Task ShowDetailAsync()
    {
        if (Ui.Selected<ExpenseRow>(_grid) is not { } row)
            return;

        Expense? expense = null;
        if (await WithServicesAsync(async s => expense = await s.Expenses.GetExpenseDetailAsync(Me, row.Id)) && expense is not null)
        {
            using var dialog = new ExpenseDetailForm(expense);
            dialog.ShowDialog(FindForm());
        }
    }

    private async Task DeleteAsync()
    {
        if (Ui.Selected<ExpenseRow>(_grid) is not { } row)
            return;
        if (!Ui.Confirm(FindForm(), $"\"{row.Title}\" gideri silinsin mi? Paylar ve bakiyeler yeniden hesaplanır."))
            return;
        await ChangeAsync(s => s.Expenses.DeleteExpenseAsync(Me, row.Id));
    }

    private record ExpenseRow(int Id, string Date, string Title, string Category, string PaidBy, string Split, string Amount, int PaidByUserId);
}
