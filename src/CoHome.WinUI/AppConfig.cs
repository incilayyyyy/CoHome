using CoHome.AI.Core;
using CoHome.DataAccess;
using Microsoft.Extensions.Configuration;

namespace CoHome.WinUI;

/// <summary>
/// Ayarları okur. Önce appsettings.json, varsa üzerine appsettings.Local.json yüklenir.
/// appsettings.Local.json .gitignore'da olduğu için kişisel ayarlar ve API anahtarları repoya girmez.
/// </summary>
public static class AppConfig
{
    private static readonly IConfigurationRoot Configuration = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: true)
        .AddJsonFile("appsettings.Local.json", optional: true)
        .Build();

    public static string ConnectionString =>
        Configuration.GetConnectionString("CoHomeDb") ?? DatabaseDefaults.LocalDbConnectionString;

    /// <summary>
    /// "Ai" bölümündeki yapay zeka ayarları. Anahtar boşsa uygulama demo modunda çalışır.
    /// </summary>
    public static AiOptions Ai => new()
    {
        Provider = Configuration["Ai:Provider"] ?? "Gemini",
        ApiKey = Configuration["Ai:ApiKey"],
        Model = Configuration["Ai:Model"],
        TimeoutSeconds = int.TryParse(Configuration["Ai:TimeoutSeconds"], out var timeout) ? timeout : 60
    };
}
