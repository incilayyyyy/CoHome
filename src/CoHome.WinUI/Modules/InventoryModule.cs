using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.WinUI.Common;
using CoHome.WinUI.Forms;

namespace CoHome.WinUI.Modules;

/// <summary>Stok ve alışveriş listesi: azalan ürünler, miktar artır/azalt, listeye ekle, "aldım".</summary>
public class InventoryModule : ModuleBase
{
    private readonly DataGridView _stock = Ui.Grid();
    private readonly DataGridView _shopping = Ui.Grid();
    private readonly CheckBox _showBought = new() { Text = "Alınanları da göster", AutoSize = true, Margin = new Padding(8, 8, 3, 3) };

    public override string Title => "Stok ve alışveriş listesi";

    public InventoryModule()
    {
        Ui.AddColumn(_stock, "Ürün", nameof(StockRow.Name), 130);
        Ui.AddColumn(_stock, "Miktar", nameof(StockRow.Quantity), 60, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_stock, "En az", nameof(StockRow.Min), 50, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_stock, "Durum", nameof(StockRow.State), 60);

        Ui.AddColumn(_shopping, "Ürün", nameof(ShoppingRow.Name), 130);
        Ui.AddColumn(_shopping, "Miktar", nameof(ShoppingRow.Quantity), 50, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_shopping, "İsteyen", nameof(ShoppingRow.RequestedBy), 90);
        Ui.AddColumn(_shopping, "Durum", nameof(ShoppingRow.State), 100);

        var stockPanel = new Panel();
        var stockBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
        stockBar.Controls.Add(Ui.Button("Yeni ürün", async (_, _) => await EditItemAsync(null), primary: true));
        stockBar.Controls.Add(Ui.Button("+1", async (_, _) => await AdjustAsync(1)));
        stockBar.Controls.Add(Ui.Button("−1", async (_, _) => await AdjustAsync(-1)));
        stockBar.Controls.Add(Ui.Button("Düzenle", async (_, _) => await EditItemAsync(Ui.Selected<StockRow>(_stock))));
        stockBar.Controls.Add(Ui.Button("Listeye ekle", async (_, _) => await AddToListAsync()));
        if (Session.IsAdmin)
            stockBar.Controls.Add(Ui.Button("Sil", async (_, _) => await DeleteItemAsync()));
        stockPanel.Controls.Add(_stock);
        stockPanel.Controls.Add(stockBar);
        _stock.Dock = DockStyle.Fill;

        var shoppingPanel = new Panel();
        var shoppingBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
        shoppingBar.Controls.Add(Ui.Button("Listeye ürün ekle", async (_, _) => await AddShoppingAsync(null), primary: true));
        shoppingBar.Controls.Add(Ui.Button("Aldım", async (_, _) => await MarkBoughtAsync()));
        shoppingBar.Controls.Add(Ui.Button("İptal", async (_, _) => await CancelShoppingAsync()));
        shoppingBar.Controls.Add(_showBought);
        shoppingPanel.Controls.Add(_shopping);
        shoppingPanel.Controls.Add(shoppingBar);
        _shopping.Dock = DockStyle.Fill;
        _showBought.CheckedChanged += async (_, _) => await ReloadAsync();

        var layout = new TableLayoutPanel { ColumnCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(Ui.Card("Evdeki stok", stockPanel), 0, 0);
        layout.Controls.Add(Ui.Card("Alışveriş listesi", shoppingPanel), 1, 0);
        BuildLayout(layout);
    }

    protected override async Task LoadDataAsync()
    {
        await using var scope = Services.CreateScope();
        var stock = await scope.Inventory.GetInventoryAsync(Me);
        var shopping = await scope.Inventory.GetShoppingListAsync(Me, _showBought.Checked);

        Ui.Bind(_stock, stock.OrderByDescending(i => i.IsLow).ThenBy(i => i.Name).Select(i => new StockRow(i.Id, i.Name,
            $"{Format.Number(i.Quantity)} {i.Unit}", Format.Number(i.MinQuantity), i.IsLow ? "Azaldı" : "Yeterli", i.Unit, i.Quantity, i.MinQuantity)));
        foreach (DataGridViewRow row in _stock.Rows)
            if (row.DataBoundItem is StockRow { State: "Azaldı" })
                row.DefaultCellStyle.ForeColor = Theme.Negative;

        Ui.Bind(_shopping, shopping.Select(s => new ShoppingRow(s.Id, s.Name, Format.Number(s.Quantity), s.RequestedByUser?.FullName ?? "-",
            s.Status switch
            {
                ShoppingStatus.Bought => $"Alındı ({s.BoughtByUser?.FullName})",
                ShoppingStatus.Cancelled => "İptal",
                _ => "Alınacak"
            })));
    }

    private async Task EditItemAsync(StockRow? row)
    {
        using var dialog = new InventoryItemForm(row?.Id, row?.Name, row?.Unit, row?.QuantityValue ?? 0, row?.MinValue ?? 1);
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await ReloadAsync();
    }

    private async Task AdjustAsync(decimal change)
    {
        if (Ui.Selected<StockRow>(_stock) is { } row)
            await ChangeAsync(s => s.Inventory.AdjustQuantityAsync(Me, row.Id, change));
    }

    private async Task DeleteItemAsync()
    {
        if (Ui.Selected<StockRow>(_stock) is { } row && Ui.Confirm(FindForm(), $"\"{row.Name}\" stoktan silinsin mi?"))
            await ChangeAsync(s => s.Inventory.DeleteInventoryItemAsync(Me, row.Id));
    }

    private async Task AddToListAsync()
    {
        if (Ui.Selected<StockRow>(_stock) is { } row)
            await AddShoppingAsync(row);
    }

    private async Task AddShoppingAsync(StockRow? fromStock)
    {
        using var dialog = new ShoppingItemForm(fromStock?.Id, fromStock?.Name, fromStock is null ? 1 : Math.Max(1, fromStock.MinValue - fromStock.QuantityValue));
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await ReloadAsync();
    }

    private async Task MarkBoughtAsync()
    {
        if (Ui.Selected<ShoppingRow>(_shopping) is { State: "Alınacak" } row)
            await ChangeAsync(s => s.Inventory.MarkBoughtAsync(Me, row.Id));
    }

    private async Task CancelShoppingAsync()
    {
        if (Ui.Selected<ShoppingRow>(_shopping) is { State: "Alınacak" } row)
            await ChangeAsync(s => s.Inventory.CancelShoppingItemAsync(Me, row.Id));
    }

    private record StockRow(int Id, string Name, string Quantity, string Min, string State, string Unit, decimal QuantityValue, decimal MinValue);
    private record ShoppingRow(int Id, string Name, string Quantity, string RequestedBy, string State);
}
