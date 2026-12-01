using CoHome.Business.Services;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using CoHome.Tests.TestInfrastructure;
using static CoHome.Tests.TestInfrastructure.TestDatabase;

namespace CoHome.Tests.Services;

public class InventoryAndPostServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 2, 18, 0, 0);
    private readonly TestDatabase _db = new();

    private InventoryService Inventory() => new(_db.CreateUnitOfWork(), () => Now);
    private PostService Posts() => new(_db.CreateUnitOfWork(), () => Now);

    [Fact]
    public async Task LowStock_ListsToiletPaper()
    {
        var low = await Inventory().GetLowStockAsync(Can);

        Assert.Contains(low, i => i.Name == "Tuvalet kağıdı");
        Assert.DoesNotContain(low, i => i.Name == "Çamaşır deterjanı");
    }

    [Fact]
    public async Task MarkBought_IncreasesLinkedStock()
    {
        // 1 numaralı alışveriş kalemi: 12 rulo tuvalet kağıdı (stokta 6 rulo var).
        await Inventory().MarkBoughtAsync(Can, 1);

        var inventory = await Inventory().GetInventoryAsync(Can);
        Assert.Equal(18m, inventory.Single(i => i.Name == "Tuvalet kağıdı").Quantity);
    }

    [Fact]
    public async Task AddShoppingItem_MatchesInventoryByName()
    {
        var item = await Inventory().AddShoppingItemAsync(Burak, "çöp poşeti", 2);

        Assert.Equal(3, item.InventoryItemId);
    }

    [Fact]
    public async Task AdjustQuantity_NeverGoesBelowZero()
    {
        var item = await Inventory().AdjustQuantityAsync(Deniz, 3, -10);

        Assert.Equal(0m, item.Quantity);
    }

    [Fact]
    public async Task Complaints_CanBeFilteredByType()
    {
        await Posts().CreateComplaintAsync(Burak, "Gece gürültü", "Hafta içi gece yarısından sonra müzik sesi geliyor.", Can);

        var complaints = await Posts().GetPostsAsync<Complaint>(Ayse);
        var all = await Posts().GetAllPostsAsync(Ayse);

        Assert.Equal(2, complaints.Count);
        Assert.Equal(4, all.Count);
    }

    [Fact]
    public async Task OtherResident_CannotChangeStatus()
    {
        // 2 numaralı gönderi: Can'ın açtığı arıza.
        await Assert.ThrowsAsync<AuthorizationException>(() => Posts().UpdateStatusAsync(Burak, 2, PostStatus.Resolved));
    }

    [Fact]
    public async Task Resolve_SetsResolvedAt()
    {
        await Posts().UpdateStatusAsync(Ayse, 2, PostStatus.Resolved);

        var post = (await Posts().GetPostsAsync<MaintenanceRequest>(Ayse)).Single();
        Assert.Equal(Now, post.ResolvedAt);
        Assert.Equal("Arıza", post.DisplayType);
    }

    public void Dispose() => _db.Dispose();
}
