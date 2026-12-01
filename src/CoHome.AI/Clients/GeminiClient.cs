using System.Net.Http.Json;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Text.Json.Nodes;
using CoHome.AI.Core;

namespace CoHome.AI.Clients;

/// <summary>
/// Google Gemini API istemcisi (generateContent uç noktası).
/// Ayarlarda model adı verilmezse, anahtarın erişebildiği modeller Google'dan sorulur ve uygun bir
/// "flash" modeli otomatik seçilir. Google eski modelleri kaldırdığında uygulama böylece kendiliğinden uyum sağlar.
/// </summary>
public class GeminiClient : AiClientBase
{
    /// <summary>Model listesi alınamazsa kullanılan takma ad (Google'ın güncel flash modelini gösterir).</summary>
    public const string DefaultModel = "gemini-flash-latest";
    private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models/";

    // Aynı uygulama içinde model listesi bir kez sorulur.
    private static string? s_autoSelectedModel;

    // Hız ve kararlılık için elenen model türleri.
    private static readonly string[] ExcludedWords =
        { "preview", "exp", "tts", "image", "live", "audio", "embedding", "thinking", "8b", "native", "computer", "robotics" };

    public GeminiClient(HttpClient httpClient, AiOptions options) : base(httpClient, options, DefaultModel)
    {
    }

    public override string ProviderName => "Gemini";

    protected override async Task PrepareAsync(CancellationToken cancellationToken)
    {
        if (ModelConfigured)
            return;

        s_autoSelectedModel ??= ChooseModel(await ListModelsAsync(cancellationToken));
        if (s_autoSelectedModel is not null)
            ModelName = s_autoSelectedModel;
    }

    protected override async Task<bool> TryRecoverFromMissingModelAsync(CancellationToken cancellationToken)
    {
        var chosen = ChooseModel(await ListModelsAsync(cancellationToken));
        if (chosen is null || chosen == ModelName)
            return false;

        ModelName = chosen;
        s_autoSelectedModel = chosen;
        return true;
    }

    /// <summary>Testler için: otomatik seçilen modeli unutur.</summary>
    internal static void ResetModelCache() => s_autoSelectedModel = null;

    /// <summary>Anahtarın generateContent ile kullanabildiği modellerin adları. Hata olursa boş liste.</summary>
    internal async Task<List<string>> ListModelsAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "https://generativelanguage.googleapis.com/v1beta/models?pageSize=1000");
            request.Headers.Add("x-goog-api-key", ApiKey);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));

            using var response = await Http.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
                return new List<string>();

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
            if (!document.RootElement.TryGetProperty("models", out var models))
                return new List<string>();

            return models.EnumerateArray()
                .Where(m => m.TryGetProperty("supportedGenerationMethods", out var methods)
                            && methods.EnumerateArray().Any(x => x.GetString() == "generateContent"))
                .Select(m => m.GetProperty("name").GetString() ?? string.Empty)
                .Select(n => n.StartsWith("models/") ? n["models/".Length..] : n)
                .Where(n => n.Length > 0)
                .ToList();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException
                                       or KeyNotFoundException or InvalidOperationException)
        {
            return new List<string>();
        }
    }

    /// <summary>
    /// Listeden en uygun modeli seçer: kararlı (preview olmayan) bir "flash" modeli; hızlı olduğu için
    /// "flash-lite" önce, aynı türde sürümü en yüksek olan. Uygun model yoksa null.
    /// </summary>
    internal static string? ChooseModel(IEnumerable<string> modelNames)
    {
        var flash = modelNames
            .Where(n => n.StartsWith("gemini-", StringComparison.OrdinalIgnoreCase)
                        && n.Contains("flash", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var stable = flash.Where(n => !ExcludedWords.Any(w => n.Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        var pool = stable.Count > 0 ? stable : flash;

        return pool
            .OrderByDescending(n => n.Contains("lite", StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(ParseVersion)
            .ThenByDescending(n => n.Contains("latest", StringComparison.OrdinalIgnoreCase) ? 0 : 1) // sürüm numaralı ad tercih edilir
            .ThenBy(n => n.Length)
            .FirstOrDefault();
    }

    private static decimal ParseVersion(string name)
    {
        var match = Regex.Match(name, @"gemini-(\d+(?:\.\d+)?)");
        return match.Success && decimal.TryParse(match.Groups[1].Value, System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture, out var version)
            ? version
            : 0m;
    }

    protected override HttpRequestMessage BuildHttpRequest(AiRequest request)
    {
        var parts = new JsonArray { new JsonObject { ["text"] = request.UserPrompt } };
        if (request.HasImage)
        {
            parts.Add(new JsonObject
            {
                ["inline_data"] = new JsonObject
                {
                    ["mime_type"] = request.ImageMimeType,
                    ["data"] = Convert.ToBase64String(request.ImageBytes!)
                }
            });
        }

        var body = new JsonObject
        {
            ["contents"] = new JsonArray { new JsonObject { ["role"] = "user", ["parts"] = parts } },
            ["generationConfig"] = new JsonObject { ["temperature"] = 0.2 }
        };

        if (!string.IsNullOrWhiteSpace(request.SystemPrompt))
            body["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray { new JsonObject { ["text"] = request.SystemPrompt } } };

        if (request.ExpectJson)
            body["generationConfig"]!["responseMimeType"] = "application/json";

        var message = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}{ModelName}:generateContent")
        {
            Content = JsonContent.Create(body)
        };
        // Anahtar adres satırında değil başlıkta gönderilir; böylece kayıtlarda görünmez.
        message.Headers.Add("x-goog-api-key", ApiKey);
        return message;
    }

    protected override string ParseResponseText(string responseBody)
    {
        try
        {
            using var document = JsonDocument.Parse(responseBody);
            var candidates = document.RootElement.GetProperty("candidates");
            if (candidates.GetArrayLength() == 0)
                throw new AiServiceException("Gemini yanıt üretmedi (içerik filtresine takılmış olabilir).");

            var texts = candidates[0].GetProperty("content").GetProperty("parts")
                .EnumerateArray()
                .Where(p => p.TryGetProperty("text", out _))
                .Select(p => p.GetProperty("text").GetString());

            return string.Concat(texts);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new AiServiceException("Gemini yanıtı beklenen biçimde değil.", ex);
        }
    }
}
