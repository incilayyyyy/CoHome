using CoHome.Entities.Common;

namespace CoHome.Entities;

/// <summary>
/// Evdeki ortak stok ürünü (ör. tuvalet kağıdı, deterjan).
/// </summary>
public class InventoryItem : BaseEntity, IHouseScoped
{
    public int HouseId { get; set; }
    public House? House { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Unit { get; set; } = "adet";

    public decimal Quantity { get; set; }

    /// <summary>Miktar bunun altına düşünce "azalıyor" uyarısı verilir.</summary>
    public decimal MinQuantity { get; set; }

    public bool IsLow => Quantity < MinQuantity;
}
