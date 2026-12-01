using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using CoHome.AI.Core;

namespace CoHome.AI.Clients;

/// <summary>
/// OpenAI API istemcisi (Chat Completions uç noktası). Gemini kotası dolarsa yedek olarak kullanılır.
/// </summary>
public class OpenAiClient : AiClientBase
{
    public const string DefaultModel = "gpt-4o-mini";
    private const string Url = "https://api.openai.com/v1/chat/completions";

    public OpenAiClient(HttpClient httpClient, AiOptions options) : base(httpClient, options, DefaultModel)
    {
    }

    public override string ProviderName => "OpenAI";

    protected override HttpRequestMessage BuildHttpRequest(AiRequest request)
    {
        var messages = new JsonArray();
        if (!string.IsNullOrWhiteSpace(request.SystemPrompt))
            messages.Add(new JsonObject { ["role"] = "system", ["content"] = request.SystemPrompt });

        var content = new JsonArray { new JsonObject { ["type"] = "text", ["text"] = request.UserPrompt } };
        if (request.HasImage)
        {
            var dataUrl = $"data:{request.ImageMimeType};base64,{Convert.ToBase64String(request.ImageBytes!)}";
            content.Add(new JsonObject { ["type"] = "image_url", ["image_url"] = new JsonObject { ["url"] = dataUrl } });
        }
        messages.Add(new JsonObject { ["role"] = "user", ["content"] = content });

        var body = new JsonObject
        {
            ["model"] = ModelName,
            ["messages"] = messages,
            ["temperature"] = 0.2
        };
        if (request.ExpectJson)
            body["response_format"] = new JsonObject { ["type"] = "json_object" };

        var message = new HttpRequestMessage(HttpMethod.Post, Url) { Content = JsonContent.Create(body) };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ApiKey);
        return message;
    }

    protected override string ParseResponseText(string responseBody)
    {
        try
        {
            using var document = JsonDocument.Parse(responseBody);
            return document.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()
                   ?? string.Empty;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            throw new AiServiceException("OpenAI yanıtı beklenen biçimde değil.", ex);
        }
    }
}
