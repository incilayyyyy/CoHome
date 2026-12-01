namespace CoHome.AI.Core;

/// <summary>
/// Bir yapay zeka sağlayıcısıyla konuşan istemci. Gemini, OpenAI ve demo modu bu arayüzü uygular;
/// uygulamanın geri kalanı hangi sağlayıcının kullanıldığını bilmez.
/// </summary>
public interface IAiClient
{
    string ProviderName { get; }

    string ModelName { get; }

    Task<AiResponse> SendAsync(AiRequest request, CancellationToken cancellationToken = default);
}
