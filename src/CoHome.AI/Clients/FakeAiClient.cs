using CoHome.AI.Core;

namespace CoHome.AI.Clients;

/// <summary>
/// Demo modu: internete çıkmadan hazır örnek yanıtlar döndürür.
/// API anahtarı yokken, birim testlerde ve sunumda internet sorun çıkarırsa kullanılır.
/// </summary>
public class FakeAiClient : IAiClient
{
    private readonly Dictionary<AiFeature, string> _responses = new()
    {
        [AiFeature.ReceiptReading] = """
            {
              "storeName": "Örnek Market",
              "date": "2026-12-05",
              "total": 312.50,
              "items": [
                { "name": "Tuvalet kağıdı 12'li", "quantity": 1, "unitPrice": 149.90, "amount": 149.90, "suggestedCategory": "Temizlik", "isShared": true, "reason": "Evde ortak kullanılan ürün" },
                { "name": "Bulaşık deterjanı", "quantity": 1, "unitPrice": 64.90, "amount": 64.90, "suggestedCategory": "Temizlik", "isShared": true, "reason": "Ortak mutfak ürünü" },
                { "name": "Süt 1 L", "quantity": 2, "unitPrice": 28.50, "amount": 57.00, "suggestedCategory": "Market", "isShared": true, "reason": "Ortak buzdolabı" },
                { "name": "Çikolata", "quantity": 2, "unitPrice": 20.35, "amount": 40.70, "suggestedCategory": "Kişisel", "isShared": false, "reason": "Atıştırmalık, genelde kişisel" }
              ]
            }
            """,
        [AiFeature.Mediation] = """
            {
              "summary": "Şikayeti yazan kişi mutfak işlerinin dengesiz dağıldığını düşünüyor. Kayıtlar son 30 günde mutfak temizliğinin bir kez gecikmeyle yapıldığını gösteriyor; konu kişisel değil, planlamayla ilgili görünüyor.",
              "facts": [
                "Sakin B son 30 günde 2 görev aldı ve hepsini zamanında tamamladı.",
                "Sakin C'nin 1 görevi gecikmeli tamamlandı."
              ],
              "suggestion": "Önümüzdeki iki hafta mutfak temizliğini Sakin C üstlensin; böylece geçen haftaki gecikme telafi edilmiş olur ve iş yükü dengelenir.",
              "actions": [
                { "type": "assign", "taskName": "Mutfak temizliği", "resident": "Sakin C", "dueDate": "2026-12-13" },
                { "type": "assign", "taskName": "Mutfak temizliği", "resident": "Sakin C", "dueDate": "2026-12-20" }
              ]
            }
            """,
        [AiFeature.TaskExplanation] = """
            { "explanations": [ { "resident": "Sakin A", "text": "Geçen haftalarda daha az görev aldığı için bu hafta zor görevler ona verildi." } ] }
            """,
        [AiFeature.ReportSummary] = """
            { "summary": "Bu ay ev giderleri bir önceki aya göre dengeli seyretti; en büyük kalem faturalar oldu. Görevlerin büyük kısmı zamanında yapıldı.", "advice": "Gecikmeleri azaltmak için görevleri hafta başında takvime eklemeyi deneyin." }
            """
    };

    public string ProviderName => "Demo";

    public string ModelName => "demo-mode";

    /// <summary>Testlerde belirli bir özellik için farklı yanıt vermek amacıyla kullanılır.</summary>
    public void SetResponse(AiFeature feature, string json) => _responses[feature] = json;

    public async Task<AiResponse> SendAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Gerçek bir servisi andırması için kısa bir bekleme.
        await Task.Delay(300, cancellationToken);

        var text = _responses.TryGetValue(request.Feature, out var json) ? json : "{ \"message\": \"Demo modu\" }";
        return new AiResponse(text, ProviderName, ModelName, 300);
    }
}
