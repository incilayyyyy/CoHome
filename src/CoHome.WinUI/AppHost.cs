using CoHome.AI.Clients;
using CoHome.Business.Application;

namespace CoHome.WinUI;

/// <summary>
/// Uygulama boyunca yaşayan iki nesne: servis fabrikası ve giriş yapan kullanıcının oturumu.
/// Program.cs açılışta Initialize'ı çağırır; formlar buradan erişir.
/// </summary>
public static class AppHost
{
    // Tek HttpClient tüm uygulama boyunca kullanılır (her istekte yenisini açmak soket tüketir).
    private static readonly HttpClient SharedHttpClient = new();

    private static ServiceFactory? _services;

    public static ServiceFactory Services =>
        _services ?? throw new InvalidOperationException("AppHost.Initialize çağrılmadı.");

    public static UserSession Session { get; } = new();

    public static void Initialize()
    {
        var aiClient = AiClientFactory.Create(AppConfig.Ai, SharedHttpClient);
        _services = new ServiceFactory(Program.CreateDbContext, aiClient);
    }
}
