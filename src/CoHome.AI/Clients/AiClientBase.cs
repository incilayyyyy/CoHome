using System.Diagnostics;
using System.Net;
using CoHome.AI.Core;

namespace CoHome.AI.Clients;

/// <summary>
/// Bulut yapay zeka istemcilerinin ortak kodu: zaman aşımı, tekrar deneme ve hata yönetimi.
/// Alt sınıflar yalnızca sağlayıcıya özel istek gövdesini kurar ve yanıtı ayrıştırır.
/// </summary>
public abstract class AiClientBase : IAiClient
{
    private readonly HttpClient _httpClient;
    private readonly TimeSpan _timeout;
    private readonly int _maxRetries;

    /// <summary>API anahtarı yalnızca bu sınıf ve alt sınıfları tarafından görülebilir.</summary>
    protected string ApiKey { get; }

    protected AiClientBase(HttpClient httpClient, AiOptions options, string defaultModel)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ApiKey))
            throw new AiServiceException($"{GetType().Name} için API anahtarı tanımlanmamış.");

        _httpClient = httpClient;
        _timeout = TimeSpan.FromSeconds(Math.Max(5, options.TimeoutSeconds));
        _maxRetries = Math.Max(0, options.MaxRetries);
        ApiKey = options.ApiKey;
        ModelName = string.IsNullOrWhiteSpace(options.Model) ? defaultModel : options.Model;
    }

    public abstract string ProviderName { get; }

    public string ModelName { get; }

    public async Task<AiResponse> SendAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var stopwatch = Stopwatch.StartNew();
        Exception? lastError = null;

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
                using var httpResponse = await _httpClient.SendAsync(httpRequest, timeoutSource.Token);
                var body = await httpResponse.Content.ReadAsStringAsync(timeoutSource.Token);

                if (httpResponse.IsSuccessStatusCode)
                {
                    var text = ParseResponseText(body);
                    return new AiResponse(text, ProviderName, ModelName, stopwatch.ElapsedMilliseconds);
                }

                lastError = new AiServiceException(DescribeError(httpResponse.StatusCode));
                if (!IsTransient(httpResponse.StatusCode))
                    throw lastError;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                lastError = new AiServiceException($"Yapay zeka {_timeout.TotalSeconds:0} saniye içinde yanıt vermedi.");
            }
            catch (HttpRequestException ex)
            {
                lastError = new AiServiceException("Yapay zeka servisine bağlanılamadı. İnternet bağlantınızı kontrol edin.", ex);
            }
        }

        throw lastError ?? new AiServiceException("Yapay zeka isteği başarısız oldu.");
    }

    /// <summary>Sağlayıcıya özel HTTP isteğini oluşturur.</summary>
    protected abstract HttpRequestMessage BuildHttpRequest(AiRequest request);

    /// <summary>Sağlayıcının yanıt gövdesinden modelin yazdığı metni çıkarır.</summary>
    protected abstract string ParseResponseText(string responseBody);

    private static bool IsTransient(HttpStatusCode status) =>
        status == HttpStatusCode.TooManyRequests || (int)status >= 500;

    private string DescribeError(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => $"{ProviderName} API anahtarı geçersiz ya da yetkisiz.",
        HttpStatusCode.TooManyRequests => $"{ProviderName} kullanım kotası doldu. Biraz bekleyip tekrar deneyin ya da diğer sağlayıcıya geçin.",
        HttpStatusCode.BadRequest => $"{ProviderName} isteği kabul etmedi (400).",
        _ => $"{ProviderName} servisi hata döndürdü ({(int)status})."
    };
}
