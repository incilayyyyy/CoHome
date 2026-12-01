using System.Globalization;
using CoHome.AI.Core;

namespace CoHome.AI.Receipts;

/// <summary>
/// Fiş fotoğrafını görsel okuyabilen bir modele gönderir ve yanıtı doğrular.
/// </summary>
public class ReceiptReader : IReceiptReader
{
    /// <summary>Kalemler toplamı ile fiş toplamı arasında izin verilen fark (TL).</summary>
    public const decimal AllowedDifference = 1m;

    private const string SystemPrompt = """
        Sen Türkiye'deki market fişlerini okuyan bir asistansın. Fotoğraftaki fişi oku ve YALNIZCA aşağıdaki şemaya uyan JSON döndür:
        {
          "storeName": "mağaza adı ya da null",
          "date": "YYYY-MM-DD ya da null",
          "total": fişteki genel toplam (sayı),
          "items": [
            { "name": "ürün adı", "quantity": adet (sayı), "unitPrice": birim fiyat (sayı), "amount": satır tutarı (sayı),
              "suggestedCategory": "verilen kategorilerden biri", "isShared": true/false, "reason": "kısa gerekçe" }
          ]
        }
        Kurallar:
        - Sayılarda ondalık ayırıcı olarak nokta kullan (ör. 64.90). Para birimi yazma.
        - KDV, ara toplam, ödeme şekli ve para üstü satırlarını kalem olarak ekleme.
        - İndirim varsa ilgili ürünün tutarından düş; eksi tutarlı kalem oluşturma.
        - isShared: Temizlik malzemeleri, tuvalet kağıdı, temel gıda gibi evde ortak kullanılan ürünler için true;
          atıştırmalık, kişisel bakım, sigara, kişiye özel içecekler için false.
        - suggestedCategory her zaman verilen kategori listesinden biri olmalı.
        - Okuyamadığın alanları null bırak, uydurma.
        """;

    private readonly IAiClient _client;

    public ReceiptReader(IAiClient client)
    {
        _client = client;
    }

    public async Task<ReceiptReadResult> ReadAsync(byte[] image, string mimeType, IReadOnlyList<string> categoryNames,
        IReadOnlyList<string> inventoryNames, CancellationToken cancellationToken = default)
    {
        if (image is not { Length: > 0 })
            throw new ArgumentException("Fiş görseli boş.", nameof(image));

        var request = new AiRequest
        {
            Feature = AiFeature.ReceiptReading,
            SystemPrompt = SystemPrompt,
            UserPrompt = $"Kategoriler: {string.Join(", ", categoryNames)}\nStoktaki ürünler: {string.Join(", ", inventoryNames)}\nFişi oku.",
            ImageBytes = image,
            ImageMimeType = mimeType,
            ExpectJson = true
        };

        var (dto, response) = await _client.SendForJsonAsync<ReceiptDto>(request, cancellationToken);
        return Normalize(dto, response, categoryNames, inventoryNames);
    }

    /// <summary>Model yanıtını temizler, eksikleri tamamlar ve uyarıları üretir.</summary>
    internal static ReceiptReadResult Normalize(ReceiptDto dto, AiResponse response,
        IReadOnlyList<string> categoryNames, IReadOnlyList<string> inventoryNames)
    {
        var result = new ReceiptReadResult
        {
            StoreName = string.IsNullOrWhiteSpace(dto.StoreName) ? null : dto.StoreName.Trim(),
            Date = ParseDate(dto.Date),
            RawJson = response.Text,
            ModelName = $"{response.Provider}/{response.Model}"
        };

        foreach (var item in dto.Items ?? new List<ReceiptItemDto>())
        {
            if (string.IsNullOrWhiteSpace(item.Name))
                continue;

            var quantity = item.Quantity is > 0 ? item.Quantity.Value : 1m;
            var amount = item.Amount ?? 0m;
            var unitPrice = item.UnitPrice ?? 0m;

            if (amount <= 0 && unitPrice > 0)
                amount = Math.Round(quantity * unitPrice, 2);
            if (unitPrice <= 0 && amount > 0)
                unitPrice = Math.Round(amount / quantity, 2);
            if (amount <= 0)
                continue;

            result.Items.Add(new ReceiptLine
            {
                Name = item.Name.Trim(),
                Quantity = quantity,
                UnitPrice = unitPrice,
                Amount = amount,
                SuggestedCategory = MatchName(item.SuggestedCategory, categoryNames),
                IsShared = item.IsShared ?? true,
                Reason = item.Reason,
                MatchedInventoryName = MatchInventory(item.Name, inventoryNames)
            });
        }

        if (result.Items.Count == 0)
            result.Warnings.Add("Fişte hiçbir kalem okunamadı. Fotoğrafı daha net çekip tekrar deneyin ya da elle girin.");

        result.Total = dto.Total is > 0 ? dto.Total.Value : result.ItemsTotal;

        var difference = Math.Abs(result.Total - result.ItemsTotal);
        if (result.Items.Count > 0 && difference > AllowedDifference)
            result.Warnings.Add($"Kalemlerin toplamı ({result.ItemsTotal:N2} TL) fiş toplamından ({result.Total:N2} TL) {difference:N2} TL farklı. Lütfen kalemleri kontrol edin.");

        if (result.Date is null)
            result.Warnings.Add("Fiş tarihi okunamadı.");

        return result;
    }

    private static DateTime? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        string[] formats = { "yyyy-MM-dd", "dd.MM.yyyy", "dd/MM/yyyy", "dd-MM-yyyy", "yyyy/MM/dd" };
        return DateTime.TryParseExact(value.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    private static string? MatchName(string? value, IReadOnlyList<string> options) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : options.FirstOrDefault(o => string.Equals(o, value.Trim(), StringComparison.CurrentCultureIgnoreCase));

    /// <summary>Fişteki ürün adı stoktaki bir ürünün adını içeriyorsa eşleştirir (ör. "Bulaşık deterjanı 750 ml").</summary>
    private static string? MatchInventory(string itemName, IReadOnlyList<string> inventoryNames)
    {
        var culture = new CultureInfo("tr-TR");
        return inventoryNames
            .OrderByDescending(n => n.Length)
            .FirstOrDefault(n => culture.CompareInfo.IndexOf(itemName, n, CompareOptions.IgnoreCase) >= 0);
    }
}

// Modelin döndürdüğü JSON'un ham hali. Alanlar boş gelebileceği için hepsi null olabilir.
internal class ReceiptDto
{
    public string? StoreName { get; set; }
    public string? Date { get; set; }
    public decimal? Total { get; set; }
    public List<ReceiptItemDto>? Items { get; set; }
}

internal class ReceiptItemDto
{
    public string? Name { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? UnitPrice { get; set; }
    public decimal? Amount { get; set; }
    public string? SuggestedCategory { get; set; }
    public bool? IsShared { get; set; }
    public string? Reason { get; set; }
}
