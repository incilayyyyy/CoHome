using System.Diagnostics;
using System.Net;
using System.Text.Json;
using CoHome.AI.Core;

namespace CoHome.AI.Clients;

/// <summary>
/// Bulut yapay zeka istemcilerinin ortak kodu: zaman aşımı, tekrar deneme ve hata yönetimi.
/// Alt sınıflar yalnızca sağlayıcıya özel istek gövdesini kurar ve yanıtı ayrıştırır.
/// </summary>
public abstract class AiClientBase : IAiClient
{
    private readonly TimeSpan _timeout;
    private readonly int _maxRetries;

    /// <summary>API anahtarı yalnızca bu sınıf ve alt sınıfları tarafından görülebilir.</summary>
    protected string ApiKey { get; }

    protected HttpClient Http { get; }

    /// <summary>Kullanıcı ayarlarda model adı yazdı mı? Yazmadıysa model otomatik seçilebilir.</summary>
    protected bool ModelConfigured { get; }

    protected AiClientBase(HttpClient httpClient, AiOptions options, string defaultModel)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ApiKey))
            throw new AiServiceException($"{GetType().Name} için API anahtarı tanımlanmamış.");

        Http = httpClient;
        _timeout = TimeSpan.FromSeconds(Math.Max(5, options.TimeoutSeconds));
        _maxRetries = Math.Max(0, options.MaxRetries);
        ApiKey = options.ApiKey;
        ModelConfigured = !string.IsNullOrWhiteSpace(options.Model);
        ModelName = ModelConfigured ? options.Model!.Trim() : defaultModel;
    }

    public abstract string ProviderName { get; }

    public string ModelName { get; protected set; }

    public async Task<AiResponse> SendAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var stopwatch = Stopwatch.StartNew();
        Exception? lastError = null;
        var modelRecoveryTried = false;

        await PrepareAsync(cancellationToken);

        for (var attempt = 0; attempt <= _maxRetries; attempt++)
        {
            if (attempt > 0)
            {
                // Artan bekleme: 1 sn, 2 sn, 4 sn...
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt - 1)), cancellationToken);
            }

            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(_timeout);

            try
            {
                using var httpRequest = BuildHttpRequest(request);
                using var httpResponse = await Http.SendAsync(httpRequest, timeoutSource.Token);
                var body = await httpResponse.Content.ReadAsStringAsync(timeoutSource.Token);

                if (httpResponse.IsSuccessStatusCode)
                {
                    var text = ParseResponseText(body);
                    return new AiResponse(text, ProviderName, ModelName, stopwatch.ElapsedMilliseconds);
                }

                // Model bulunamadıysa (kaldırılmış ya da bu anahtara kapalı) bir kez başka bir model seçilmeye çalışılır.
                if (httpResponse.StatusCode == HttpStatusCode.NotFound && !modelRecoveryTried)
                {
                    modelRecoveryTried = true;
                    if (await TryRecoverFromMissingModelAsync(cancellationToken))
                    {
                        attempt--;
                        continue;
                    }
                }

                lastError = new AiServiceException(DescribeError(httpResponse.StatusCode, body));
                if (!IsTransient(httpResponse.StatusCode))
                    throw lastError;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Zaman aşımında tekrar denenmez; kullanıcı uzun süre beklemesin.
                throw new AiServiceException($"Yapay zeka {_timeout.TotalSeconds:0} saniye içinde yanıt vermedi ({ModelName}). " +
                                             "Daha hızlı bir model seçin ya da ayarlardaki TimeoutSeconds değerini artırın.");
            }
            catch (HttpRequestException ex)
            {
                lastError = new AiServiceException("Yapay zeka servisine bağlanılamadı. İnternet bağlantınızı kontrol edin.", ex);
            }
        }

        throw lastError ?? new AiServiceException("Yapay zeka isteği başarısız oldu.");
    }

    /// <summary>İlk istekten önce yapılacak hazırlık (ör. modeli otomatik seçmek). Varsayılan: hiçbir şey.</summary>
    protected virtual Task PrepareAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Model 404 döndürdüğünde çağrılır. Alt sınıf kullanılabilir başka bir model bulup ModelName'i
    /// değiştirirse true döner ve istek tekrarlanır. Varsayılan: false.
    /// </summary>
    protected virtual Task<bool> TryRecoverFromMissingModelAsync(CancellationToken cancellationToken) => Task.FromResult(false);

    /// <summary>Sağlayıcıya özel HTTP isteğini oluşturur.</summary>
    protected abstract HttpRequestMessage BuildHttpRequest(AiRequest request);

    /// <summary>Sağlayıcının yanıt gövdesinden modelin yazdığı metni çıkarır.</summary>
    protected abstract string ParseResponseText(string responseBody);

    private static bool IsTransient(HttpStatusCode status) =>
        status == HttpStatusCode.TooManyRequests || (int)status >= 500;

    private string DescribeError(HttpStatusCode status, string body)
    {
        var message = status switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => $"{ProviderName} API anahtarı geçersiz ya da yetkisiz.",
            HttpStatusCode.TooManyRequests => $"{ProviderName} kullanım kotası doldu. Biraz bekleyip tekrar deneyin ya da diğer sağlayıcıya geçin.",
            HttpStatusCode.NotFound => $"{ProviderName} \"{ModelName}\" modelini bulamadı. Ayarlardaki model adını kontrol edin.",
            HttpStatusCode.BadRequest => $"{ProviderName} isteği kabul etmedi (400).",
            _ => $"{ProviderName} servisi hata döndürdü ({(int)status})."
        };

        var detail = ReadErrorDetail(body);
        return detail is null ? message : $"{message}\nAyrıntı: {detail}";
    }

    /// <summary>Gemini ve OpenAI hata yanıtlarındaki "error.message" alanını okur.</summary>
    private static string? ReadErrorDetail(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.TryGetProperty("error", out var error)
                && error.ValueKind == JsonValueKind.Object
                && error.TryGetProperty("message", out var message))
            {
                var text = message.GetString();
                if (string.IsNullOrWhiteSpace(text))
                    return null;
                return text.Length <= 300 ? text : text[..300] + "...";
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }
}
