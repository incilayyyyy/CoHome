namespace CoHome.WinUI.Forms;

/// <summary>Alışveriş listesine ürün ekleme (stoktaki bir ürüne bağlı ya da serbest).</summary>
public class ShoppingItemForm : DialogBase
{
    private readonly int? _inventoryItemId;
    private readonly TextBox _name;
    private readonly NumericUpDown _quantity;

    public ShoppingItemForm(int? inventoryItemId, string? name, decimal quantity) : base("Alışveriş listesine ekle")
    {
        _inventoryItemId = inventoryItemId;
        _name = AddField("Ürün", NewTextBox(name ?? ""));
        _name.ReadOnly = inventoryItemId is not null;
        _quantity = AddField("Miktar", NewNumber(quantity, 0.01m, 10_000));
    }

    protected override async Task SaveAsync()
    {
        await using var scope = Services.CreateScope();
        await scope.Inventory.AddShoppingItemAsync(Me, _name.Text, _quantity.Value, _inventoryItemId);
    }
}
