using CoHome.Business.Validation;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CoHome.Business.Services;

/// <summary>
/// Ortak stok ve alışveriş listesi.
/// </summary>
public class InventoryService : ServiceBase
{
    private readonly Func<DateTime> _now;

    public InventoryService(IUnitOfWork unitOfWork, Func<DateTime>? now = null) : base(unitOfWork)
    {
        _now = now ?? (() => DateTime.Now);
    }

    // ---------- Stok ----------

    public async Task<List<InventoryItem>> GetInventoryAsync(int actorUserId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        return await UnitOfWork.Repository<InventoryItem>().Query()
            .Where(i => i.HouseId == actor.HouseId)
            .OrderBy(i => i.Name)
            .ToListAsync();
    }

    /// <summary>Miktarı en az seviyenin altına düşmüş ürünler (panelde uyarı olarak gösterilir).</summary>
    public async Task<List<InventoryItem>> GetLowStockAsync(int actorUserId) =>
        (await GetInventoryAsync(actorUserId)).Where(i => i.IsLow).ToList();

    public async Task<InventoryItem> AddInventoryItemAsync(int actorUserId, string name, string unit, decimal quantity, decimal minQuantity)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var itemName = Guard.NotEmpty(name, nameof(name), "Ürün adı", 100);
        ValidateQuantities(quantity, minQuantity);

        var repository = UnitOfWork.Repository<InventoryItem>();
        if (await repository.AnyAsync(i => i.HouseId == actor.HouseId && i.Name == itemName))
            throw new ValidationException("Bu ürün stokta zaten var.", nameof(name));

        var item = new InventoryItem
        {
            HouseId = actor.HouseId,
            Name = itemName,
            Unit = Guard.NotEmpty(unit, nameof(unit), "Birim", 20),
            Quantity = quantity,
            MinQuantity = minQuantity
        };

        repository.Add(item);
        await UnitOfWork.SaveChangesAsync();
        return item;
    }

    public async Task UpdateInventoryItemAsync(int actorUserId, int itemId, string name, string unit, decimal quantity, decimal minQuantity)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var item = await GetInventoryItemAsync(actor, itemId);
        ValidateQuantities(quantity, minQuantity);

        item.Name = Guard.NotEmpty(name, nameof(name), "Ürün adı", 100);
        item.Unit = Guard.NotEmpty(unit, nameof(unit), "Birim", 20);
        item.Quantity = quantity;
        item.MinQuantity = minQuantity;
        await UnitOfWork.SaveChangesAsync();
    }

    /// <summary>Stok miktarını artırır ya da azaltır (ör. "1 rulo kullandım" → -1). Miktar eksiye düşmez.</summary>
    public async Task<InventoryItem> AdjustQuantityAsync(int actorUserId, int itemId, decimal change)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var item = await GetInventoryItemAsync(actor, itemId);

        item.Quantity = Math.Max(0, item.Quantity + change);
        await UnitOfWork.SaveChangesAsync();
        return item;
    }

    public async Task DeleteInventoryItemAsync(int actorUserId, int itemId)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var item = await GetInventoryItemAsync(admin, itemId);

        foreach (var shopping in await UnitOfWork.Repository<ShoppingItem>().FindAsync(s => s.InventoryItemId == itemId))
            shopping.InventoryItemId = null;

        UnitOfWork.Repository<InventoryItem>().Remove(item);
        await UnitOfWork.SaveChangesAsync();
    }

    // ---------- Alışveriş listesi ----------

    public async Task<List<ShoppingItem>> GetShoppingListAsync(int actorUserId, bool includeBought = false)
    {
        var actor = await GetActiveUserAsync(actorUserId);

        return await UnitOfWork.Repository<ShoppingItem>().Query()
            .Include(s => s.RequestedByUser)
            .Include(s => s.BoughtByUser)
            .Where(s => s.HouseId == actor.HouseId
                        && (s.Status == ShoppingStatus.Requested || (includeBought && s.Status == ShoppingStatus.Bought)))
            .OrderBy(s => s.Status).ThenBy(s => s.Name)
            .ToListAsync();
    }

    /// <summary>Listeye ürün ekler. Aynı isimde stok ürünü varsa otomatik eşleştirilir.</summary>
    public async Task<ShoppingItem> AddShoppingItemAsync(int actorUserId, string name, decimal quantity, int? inventoryItemId = null)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var itemName = Guard.NotEmpty(name, nameof(name), "Ürün adı", 100);
        Guard.Positive(quantity, nameof(quantity), "Miktar");

        InventoryItem? inventoryItem = inventoryItemId.HasValue
            ? await GetInventoryItemAsync(actor, inventoryItemId.Value)
            : (await UnitOfWork.Repository<InventoryItem>().FindAsync(i => i.HouseId == actor.HouseId))
                .FirstOrDefault(i => string.Equals(i.Name, itemName, StringComparison.CurrentCultureIgnoreCase));

        var item = new ShoppingItem
        {
            HouseId = actor.HouseId,
            Name = itemName,
            Quantity = quantity,
            InventoryItemId = inventoryItem?.Id,
            RequestedByUserId = actor.Id,
            Status = ShoppingStatus.Requested
        };

        UnitOfWork.Repository<ShoppingItem>().Add(item);
        await UnitOfWork.SaveChangesAsync();
        return item;
    }

    /// <summary>
    /// "Aldım" işareti. Stokla eşleşen ürünün miktarı artırılır.
    /// İsteğe bağlı olarak, bu alışveriş için oluşturulan gider bağlanır.
    /// </summary>
    public async Task MarkBoughtAsync(int actorUserId, int shoppingItemId, int? expenseId = null)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var item = await UnitOfWork.Repository<ShoppingItem>().GetByIdAsync(shoppingItemId)
                   ?? throw new NotFoundException("Alışveriş kalemi", shoppingItemId);
        EnsureSameHouse(actor, item.HouseId);

        if (item.Status != ShoppingStatus.Requested)
            throw new ValidationException("Bu ürün zaten alınmış ya da iptal edilmiş.");

        if (expenseId.HasValue)
        {
            var expense = await UnitOfWork.Repository<Expense>().GetByIdAsync(expenseId.Value)
                          ?? throw new NotFoundException("Gider", expenseId.Value);
            EnsureSameHouse(actor, expense.HouseId);
            item.ExpenseId = expense.Id;
        }

        item.Status = ShoppingStatus.Bought;
        item.BoughtByUserId = actor.Id;
        item.BoughtAt = _now();

        if (item.InventoryItemId.HasValue)
        {
            var inventoryItem = await UnitOfWork.Repository<InventoryItem>().GetByIdAsync(item.InventoryItemId.Value);
            if (inventoryItem is not null)
                inventoryItem.Quantity += item.Quantity;
        }

        await UnitOfWork.SaveChangesAsync();
    }

    public async Task CancelShoppingItemAsync(int actorUserId, int shoppingItemId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var item = await UnitOfWork.Repository<ShoppingItem>().GetByIdAsync(shoppingItemId)
                   ?? throw new NotFoundException("Alışveriş kalemi", shoppingItemId);
        EnsureSameHouse(actor, item.HouseId);

        if (item.RequestedByUserId != actor.Id && !actor.IsAdmin)
            throw new AuthorizationException("Bu ürünü yalnızca ekleyen kişi ya da ev yöneticisi listeden çıkarabilir.");

        item.Status = ShoppingStatus.Cancelled;
        await UnitOfWork.SaveChangesAsync();
    }

    private async Task<InventoryItem> GetInventoryItemAsync(User actor, int itemId)
    {
        var item = await UnitOfWork.Repository<InventoryItem>().GetByIdAsync(itemId)
                   ?? throw new NotFoundException("Stok ürünü", itemId);
        EnsureSameHouse(actor, item.HouseId);
        return item;
    }

    private static void ValidateQuantities(decimal quantity, decimal minQuantity)
    {
        if (quantity < 0)
            throw new ValidationException("Miktar eksi olamaz.", nameof(quantity));
        if (minQuantity < 0)
            throw new ValidationException("En az miktar eksi olamaz.", nameof(minQuantity));
    }
}
