using CoHome.Entities.Common;
using CoHome.Entities.Enums;

namespace CoHome.Entities;

/// <summary>
/// Ortak alışveriş listesindeki bir satır.
/// </summary>
public class ShoppingItem : BaseEntity, IHouseScoped
{
    public int HouseId { get; set; }
    public House? House { get; set; }

    /// <summary>Stoktaki bir ürünle eşleşiyorsa o ürün.</summary>
    public int? InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Quantity { get; set; } = 1;

    public int RequestedByUserId { get; set; }
    public User? RequestedByUser { get; set; }

    public int? BoughtByUserId { get; set; }
    public User? BoughtByUser { get; set; }

    public DateTime? BoughtAt { get; set; }

    /// <summary>Satın alınınca oluşturulan gider (isteğe bağlı).</summary>
    public int? ExpenseId { get; set; }
    public Expense? Expense { get; set; }

    public ShoppingStatus Status { get; set; } = ShoppingStatus.Requested;
}
