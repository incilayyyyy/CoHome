namespace CoHome.AI.Core;

/// <summary>
/// Yapay zeka modeline gönderilen istek: talimat (system), kullanıcı metni ve isteğe bağlı bir görsel.
/// </summary>
public class AiRequest
{
    public AiFeature Feature { get; init; } = AiFeature.General;

    /// <summary>Modelin nasıl davranacağını anlatan talimat.</summary>
    public string SystemPrompt { get; init; } = string.Empty;

    public string UserPrompt { get; init; } = string.Empty;

    /// <summary>Fiş fotoğrafı gibi bir görsel (yoksa null).</summary>
    public byte[]? ImageBytes { get; init; }

    public string ImageMimeType { get; init; } = "image/jpeg";

    /// <summary>true ise model yalnızca JSON döndürmeye zorlanır.</summary>
    public bool ExpectJson { get; init; } = true;

    public bool HasImage => ImageBytes is { Length: > 0 };
}
