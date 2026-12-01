using System.Text.Json;
using System.Text.Json.Serialization;

namespace CoHome.AI.Core;

/// <summary>
/// Modelin döndürdüğü metinden JSON nesnesini ayıklar. Modeller bazen JSON'u ```json bloğu içinde
/// ya da başına/sonuna açıklama ekleyerek döndürür; bu sınıf bu durumları temizler.
/// </summary>
public static class AiJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static T Deserialize<T>(string text)
    {
        var json = ExtractObject(text);

        try
        {
            return JsonSerializer.Deserialize<T>(json, Options)
                   ?? throw new AiServiceException("Yapay zeka boş bir yanıt döndürdü.");
        }
        catch (JsonException ex)
        {
            throw new AiServiceException("Yapay zekanın yanıtı anlaşılamadı.", ex);
        }
    }

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    /// <summary>Metindeki ilk '{' ile son '}' arasını döndürür.</summary>
    public static string ExtractObject(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new AiServiceException("Yapay zeka boş bir yanıt döndürdü.");

        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
            throw new AiServiceException("Yapay zekanın yanıtında JSON bulunamadı.");

        return text[start..(end + 1)];
    }
}
