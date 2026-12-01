using CoHome.AI.Core;
using CoHome.Business.Security;
using CoHome.DataAccess;

namespace CoHome.Business.Application;

/// <summary>
/// Uygulamanın tek "kurulum" noktası (composition root). Program.cs açılışta bir kez oluşturur;
/// ekranlar her işlem için <see cref="CreateScope"/> ile yeni bir servis kapsamı alır.
/// Hangi veritabanı ve hangi yapay zeka istemcisinin kullanılacağı yalnızca burada belirlenir.
/// </summary>
public class ServiceFactory
{
    private readonly Func<AppDbContext> _contextFactory;
    private readonly IPasswordHasher _passwordHasher;
    private readonly string _receiptFolder;
    private readonly Func<DateTime> _now;

    public ServiceFactory(Func<AppDbContext> contextFactory, IAiClient aiClient,
        string? receiptFolder = null, IPasswordHasher? passwordHasher = null, Func<DateTime>? now = null)
    {
        _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        AiClient = aiClient ?? throw new ArgumentNullException(nameof(aiClient));
        _receiptFolder = receiptFolder ?? Services.ReceiptService.DefaultStorageFolder;
        _passwordHasher = passwordHasher ?? new BCryptPasswordHasher();
        _now = now ?? (() => DateTime.Now);
    }

    /// <summary>Kullanılan yapay zeka istemcisi (ekranda "Demo modu" / model adı göstermek için).</summary>
    public IAiClient AiClient { get; }

    public bool IsDemoAi => AiClient.ProviderName == "Demo";

    public ServiceScope CreateScope() =>
        new(_contextFactory(), AiClient, _passwordHasher, _receiptFolder, _now);
}
