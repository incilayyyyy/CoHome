using CoHome.AI.Core;
using CoHome.AI.Mediation;
using CoHome.AI.Receipts;
using CoHome.AI.Reports;
using CoHome.Business.Balances;
using CoHome.Business.Distribution;
using CoHome.Business.Reports;
using CoHome.Business.Scoring;
using CoHome.Business.Security;
using CoHome.Business.Services;
using CoHome.Business.Splitting;
using CoHome.DataAccess;
using CoHome.DataAccess.Repositories;

namespace CoHome.Business.Application;

/// <summary>
/// Tek bir ekran işlemi için gereken servisler. İçinde tek bir DbContext vardır; işlem bitince Dispose edilir.
/// WinForms'ta uzun ömürlü bir DbContext eski veri gösterir ve hatalardan sonra bozulur,
/// bu yüzden her işlem kendi kapsamını açar:
/// <code>
/// using var scope = services.CreateScope();
/// var expenses = await scope.Expenses.GetExpensesAsync(session.UserId);
/// </code>
/// Servisler ilk kullanıldıklarında oluşturulur (Lazy), kullanılmayanlar için nesne üretilmez.
/// </summary>
public sealed class ServiceScope : IDisposable, IAsyncDisposable
{
    private readonly AppDbContext _context;
    private readonly IAiClient _aiClient;
    private readonly string _receiptFolder;
    private readonly Func<DateTime> _now;

    private readonly Lazy<AuthService> _auth;
    private readonly Lazy<HouseService> _house;
    private readonly Lazy<ExpenseService> _expenses;
    private readonly Lazy<PaymentService> _payments;
    private readonly Lazy<BalanceService> _balances;
    private readonly Lazy<HarmonyScoreService> _scores;
    private readonly Lazy<TaskService> _tasks;
    private readonly Lazy<InventoryService> _inventory;
    private readonly Lazy<PostService> _posts;
    private readonly Lazy<ReceiptService> _receipts;
    private readonly Lazy<MediationService> _mediation;
    private readonly Lazy<DashboardService> _dashboard;
    private readonly Lazy<ReportService> _reports;

    internal ServiceScope(AppDbContext context, IAiClient aiClient, IPasswordHasher passwordHasher,
        string receiptFolder, Func<DateTime> now)
    {
        _context = context;
        _aiClient = aiClient;
        _receiptFolder = receiptFolder;
        _now = now;
        UnitOfWork = new UnitOfWork(context);

        _auth = new(() => new AuthService(UnitOfWork, passwordHasher, _now));
        _house = new(() => new HouseService(UnitOfWork));
        _expenses = new(() => new ExpenseService(UnitOfWork, new SplitStrategyFactory(), _now));
        _payments = new(() => new PaymentService(UnitOfWork, _now));
        _balances = new(() => new BalanceService(UnitOfWork, new DebtSimplifier()));
        _scores = new(() => new HarmonyScoreService(UnitOfWork, new HarmonyScoreCalculator()));
        _tasks = new(() => new TaskService(UnitOfWork,
            new ITaskDistributionStrategy[] { new LoadBalancedDistribution(), new RoundRobinDistribution() }, _now));
        _inventory = new(() => new InventoryService(UnitOfWork, _now));
        _posts = new(() => new PostService(UnitOfWork, _now));
        _receipts = new(() => new ReceiptService(UnitOfWork, Expenses, new ReceiptReader(_aiClient), _receiptFolder, _now));
        _mediation = new(() => new MediationService(UnitOfWork, new AiMediator(_aiClient), _now));
        _dashboard = new(() => new DashboardService(UnitOfWork, Balances, _now));
        _reports = new(() => new ReportService(UnitOfWork, Balances, Scores, new AiReportSummarizer(_aiClient), _now));
    }

    public IUnitOfWork UnitOfWork { get; }

    public AuthService Auth => _auth.Value;
    public HouseService House => _house.Value;
    public ExpenseService Expenses => _expenses.Value;
    public PaymentService Payments => _payments.Value;
    public BalanceService Balances => _balances.Value;
    public HarmonyScoreService Scores => _scores.Value;
    public TaskService Tasks => _tasks.Value;
    public InventoryService Inventory => _inventory.Value;
    public PostService Posts => _posts.Value;
    public ReceiptService Receipts => _receipts.Value;
    public MediationService Mediation => _mediation.Value;
    public DashboardService Dashboard => _dashboard.Value;
    public ReportService Reports => _reports.Value;

    public void Dispose() => _context.Dispose();

    public ValueTask DisposeAsync() => _context.DisposeAsync();
}
