using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using CoHome.AI.Core;

namespace CoHome.AI.Clients;

/// <summary>
/// Google Gemini API istemcisi (generateContent uç noktası).
/// </summary>
public class GeminiClient : AiClientBase
{
    public const string DefaultModel = "gemini-2.5-flash";
    private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models/";

    public GeminiClient(HttpClient httpClient, AiOptions options) : base(httpClient, options, DefaultModel)
    {
    }

    public override string ProviderName => "Gemini";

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
