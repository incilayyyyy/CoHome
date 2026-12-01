namespace CoHome.AI.Reports;

/// <summary>Aylık raporun yapay zekaya gönderilen özet sayıları (gider kalemleri ya da notlar gönderilmez).</summary>
public class ReportSummaryInput
{
    public string PeriodName { get; init; } = string.Empty;

    public string Currency { get; init; } = "TRY";

    public decimal TotalSpent { get; init; }

    public decimal? PreviousMonthTotal { get; init; }

    /// <summary>Kategori adı → tutar.</summary>
    public IReadOnlyDictionary<string, decimal> CategoryTotals { get; init; } = new Dictionary<string, decimal>();

    public IReadOnlyList<ResidentMonthStats> Residents { get; init; } = Array.Empty<ResidentMonthStats>();

    public IReadOnlyList<string> LowStockItems { get; init; } = Array.Empty<string>();
}

/// <summary>Bir sakinin ay içindeki sayıları. Ad yalnızca anonimleştirme için kullanılır, modele gitmez.</summary>
public record ResidentMonthStats(
    int UserId,
    string FullName,
    decimal Paid,
    decimal Share,
    decimal BalanceAtMonthEnd,
    int TasksAssigned,
    int TasksOnTime,
    int TasksLate,
    int TasksMissed,
    decimal? HarmonyScore);

public class ReportSummary
{
    public string Summary { get; init; } = string.Empty;

    public string Advice { get; init; } = string.Empty;

    /// <summary>"Sağlayıcı/model", raporda kaynak olarak gösterilir.</summary>
    public string ModelName { get; init; } = string.Empty;
}

public interface IReportSummarizer
{
    Task<ReportSummary> SummarizeAsync(ReportSummaryInput input, CancellationToken cancellationToken = default);
}
