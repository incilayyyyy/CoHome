namespace CoHome.Business.Reports;

/// <summary>
/// Bir evin aylık raporu. Ekranda önizleme ve PDF çıktısı aynı nesneden üretilir;
/// rapor verisi ile görünümü birbirinden ayrıdır.
/// </summary>
public class MonthlyReport
{
    public int HouseId { get; init; }
    public string HouseName { get; init; } = string.Empty;
    public string? HouseAddress { get; init; }
    public string Currency { get; init; } = "TRY";

    public int Year { get; init; }
    public int Month { get; init; }
    public string PeriodName { get; init; } = string.Empty;
    public DateTime GeneratedAt { get; init; }
    public string GeneratedBy { get; init; } = string.Empty;

    public decimal TotalSpent { get; init; }
    public decimal PreviousMonthTotal { get; init; }
    public int ExpenseCount { get; init; }

    /// <summary>Önceki aya göre değişim yüzdesi; önceki ay harcama yoksa null.</summary>
    public decimal? ChangeFromPreviousMonthPercent =>
        PreviousMonthTotal > 0 ? Math.Round((TotalSpent - PreviousMonthTotal) / PreviousMonthTotal * 100m, 1) : null;

    public List<CategoryTotal> Categories { get; init; } = new();
    public List<ReportExpenseLine> Expenses { get; init; } = new();
    public List<ReportResidentLine> Residents { get; init; } = new();
    public List<ReportTransferLine> Transfers { get; init; } = new();
    public List<ReportTaskLine> Tasks { get; init; } = new();
    public List<string> LowStockItems { get; init; } = new();

    public decimal? HouseAverageScore { get; init; }

    /// <summary>Yapay zeka yorumu; istenmediyse ya da alınamadıysa boş.</summary>
    public string? AiSummary { get; set; }
    public string? AiAdvice { get; set; }
    public string? AiModelName { get; set; }

    /// <summary>Yapay zekaya ulaşılamadıysa kullanıcıya gösterilecek açıklama (rapor yine oluşur).</summary>
    public string? AiError { get; set; }

    public bool HasAiSummary => !string.IsNullOrWhiteSpace(AiSummary);
}

public record CategoryTotal(string Category, decimal Amount, decimal Percent);

public record ReportExpenseLine(DateTime Date, string Title, string Category, string PaidBy, decimal Amount, string SplitMethod);

public record ReportResidentLine(
    int UserId,
    string FullName,
    decimal Paid,
    decimal Share,
    decimal BalanceAtMonthEnd,
    int TasksAssigned,
    int TasksOnTime,
    int TasksLate,
    int TasksMissed,
    decimal? HarmonyScore)
{
    /// <summary>Atanan görevlerden zamanında yapılanların yüzdesi.</summary>
    public decimal? OnTimePercent => TasksAssigned > 0 ? Math.Round(TasksOnTime * 100m / TasksAssigned, 0) : null;
}

public record ReportTransferLine(string From, string To, decimal Amount);

public record ReportTaskLine(DateTime DueDate, string TaskName, string AssignedTo, string Status);
