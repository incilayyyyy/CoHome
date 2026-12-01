using CoHome.AI.Clients;
using CoHome.AI.Core;
using CoHome.AI.Receipts;

namespace CoHome.Tests.AI;

public class ReceiptReaderTests
{
    private static readonly string[] Categories = ["Market", "Temizlik", "Kişisel"];
    private static readonly string[] Inventory = ["Tuvalet kağıdı", "Bulaşık deterjanı"];

    [Fact]
    public async Task DemoMode_ReadsItemsAndMatchesInventory()
    {
        var result = await new ReceiptReader(new FakeAiClient()).ReadAsync([1, 2, 3], "image/jpeg", Categories, Inventory);

        Assert.Equal(4, result.Items.Count);
        Assert.Equal(312.50m, result.Total);
        Assert.Equal(result.Total, result.ItemsTotal);
        Assert.Empty(result.Warnings);
        Assert.Equal("Tuvalet kağıdı", result.Items[0].MatchedInventoryName);
        Assert.False(result.Items.Single(i => i.Name == "Çikolata").IsShared);
    }

    [Fact]
    public async Task TotalMismatch_ProducesWarning()
    {
        var fake = new FakeAiClient();
        fake.SetResponse(AiFeature.ReceiptReading, """
            { "storeName": "A101", "date": "2026-12-05", "total": 200,
              "items": [ { "name": "Ekmek", "quantity": 2, "unitPrice": 15, "amount": 30, "suggestedCategory": "market", "isShared": true } ] }
            """);

        var result = await new ReceiptReader(fake).ReadAsync([1], "image/jpeg", Categories, Inventory);

        Assert.Single(result.Warnings);
        Assert.Contains("170,00", result.Warnings[0].Replace('.', ','));
        Assert.Equal("Market", result.Items[0].SuggestedCategory); // büyük-küçük harf düzeltildi
    }

    [Fact]
    public async Task MissingAmounts_AreCompleted_AndUnknownCategoryDropped()
    {
        var fake = new FakeAiClient();
        fake.SetResponse(AiFeature.ReceiptReading, """
            { "total": null, "date": "05.12.2026",
              "items": [
                { "name": "Peynir", "quantity": 2, "unitPrice": 95.5, "suggestedCategory": "Şarküteri" },
                { "name": "Su", "amount": 12 },
                { "name": "", "amount": 50 }
              ] }
            """);

        var result = await new ReceiptReader(fake).ReadAsync([1], "image/jpeg", Categories, Inventory);

        Assert.Equal(2, result.Items.Count);
        Assert.Equal(191m, result.Items[0].Amount);
        Assert.Null(result.Items[0].SuggestedCategory);
        Assert.Equal(12m, result.Items[1].UnitPrice);
        Assert.Equal(203m, result.Total);
        Assert.Equal(new DateTime(2026, 12, 5), result.Date);
    }
}
