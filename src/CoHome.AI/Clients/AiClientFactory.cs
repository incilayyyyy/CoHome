using CoHome.AI.Core;

namespace CoHome.AI.Clients;

/// <summary>
/// Ayarlara göre doğru istemciyi oluşturur. API anahtarı yoksa demo moduna geçilir.
/// </summary>
public static class AiClientFactory
{
    public const string ApiKeyEnvironmentVariable = "COHOME_AI_KEY";

    public static IAiClient Create(AiOptions options, HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(options);

        var apiKey = string.IsNullOrWhiteSpace(options.ApiKey)
            ? Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable)
            : options.ApiKey;

        if (string.IsNullOrWhiteSpace(apiKey) || IsProvider(options, "Fake"))
            return new FakeAiClient();

        var effective = new AiOptions
        {
            Provider = options.Provider,
            ApiKey = apiKey,
            Model = options.Model,
            TimeoutSeconds = options.TimeoutSeconds,
            MaxRetries = options.MaxRetries
        };

        if (IsProvider(options, "OpenAI"))
            return new OpenAiClient(httpClient, effective);

        if (IsProvider(options, "Gemini"))
            return new GeminiClient(httpClient, effective);

        throw new AiServiceException($"Bilinmeyen yapay zeka sağlayıcısı: {options.Provider}");
    }

    private static bool IsProvider(AiOptions options, string name) =>
        string.Equals(options.Provider, name, StringComparison.OrdinalIgnoreCase);
}
