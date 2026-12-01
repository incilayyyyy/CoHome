namespace CoHome.WinUI.Forms;

/// <summary>Stok ürünü ekleme / düzenleme.</summary>
public class InventoryItemForm : DialogBase
{
    private readonly int? _itemId;
    private readonly TextBox _name;
    private readonly TextBox _unit;
    private readonly NumericUpDown _quantity;
    private readonly NumericUpDown _min;

    public InventoryItemForm(int? itemId, string? name, string? unit, decimal quantity, decimal min)
        : base(itemId is null ? "Yeni stok ürünü" : "Stok ürününü düzenle")
    {
        _itemId = itemId;
        _name = AddField("Ürün", NewTextBox(name ?? ""));
        _unit = AddField("Birim (adet, rulo, kg...)", NewTextBox(unit ?? "adet"));
        _quantity = AddField("Mevcut miktar", NewNumber(quantity, 0, 10_000));
        _min = AddField("En az olması gereken", NewNumber(min, 0, 10_000));
    }

    protected override async Task SaveAsync()
    {
        await using var scope = Services.CreateScope();
        if (_itemId is int id)
            await scope.Inventory.UpdateInventoryItemAsync(Me, id, _name.Text, _unit.Text, _quantity.Value, _min.Value);
        else
            await scope.Inventory.AddInventoryItemAsync(Me, _name.Text, _unit.Text, _quantity.Value, _min.Value);
    }
}
