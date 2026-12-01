namespace CoHome.AI.Core;

/// <summary>
/// Yapay zeka ayarları. appsettings.Local.json dosyasının "Ai" bölümünden ya da
/// COHOME_AI_KEY ortam değişkeninden okunur. API anahtarı asla repoya eklenmez.
/// </summary>
public class AiOptions
{
    /// <summary>"Gemini", "OpenAI" ya da "Fake" (demo modu).</summary>
    public string Provider { get; set; } = "Gemini";

    public string? ApiKey { get; set; }

    /// <summary>
    /// Boş bırakılması önerilir: Gemini'de anahtarın erişebildiği uygun model otomatik seçilir.
    /// </summary>
    public string? Model { get; set; }

    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>Geçici hatalarda (ağ, 429, 5xx) kaç kez tekrar denenecek.</summary>
    public int MaxRetries { get; set; } = 2;
}
