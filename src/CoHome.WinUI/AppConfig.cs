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
}
