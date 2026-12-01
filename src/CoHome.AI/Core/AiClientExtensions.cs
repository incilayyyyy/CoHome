namespace CoHome.AI.Core;

public static class AiClientExtensions
{
    private const string JsonReminder =
        "\n\nÖNEMLİ: Önceki yanıtın geçerli JSON değildi. Yalnızca istenen şemaya uyan geçerli bir JSON nesnesi döndür, başka hiçbir metin yazma.";

    /// <summary>
    /// İsteği gönderir ve yanıtı T türüne çevirir. Yanıt geçerli JSON değilse bir kez daha,
    /// "yalnızca geçerli JSON döndür" uyarısıyla sorulur. Yine olmazsa AiServiceException fırlatılır.
    /// </summary>
    public static async Task<(T Result, AiResponse Response)> SendForJsonAsync<T>(
        this IAiClient client, AiRequest request, CancellationToken cancellationToken = default)
    {
        var response = await client.SendAsync(request, cancellationToken);

        try
        {
            return (AiJson.Deserialize<T>(response.Text), response);
        }
        catch (AiServiceException)
        {
            var retryRequest = new AiRequest
            {
                Feature = request.Feature,
                SystemPrompt = request.SystemPrompt,
                UserPrompt = request.UserPrompt + JsonReminder,
                ImageBytes = request.ImageBytes,
                ImageMimeType = request.ImageMimeType,
                ExpectJson = true
            };

            response = await client.SendAsync(retryRequest, cancellationToken);
            return (AiJson.Deserialize<T>(response.Text), response);
        }
    }
}
