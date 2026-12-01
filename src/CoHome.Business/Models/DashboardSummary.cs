namespace CoHome.Business.Models;

/// <summary>Ana sayfadaki özet kartlarının verisi; tek sorguda hazırlanır.</summary>
public class DashboardSummary
{
    public string HouseName { get; init; } = string.Empty;

    public string Currency { get; init; } = "TRY";

    public string UserFullName { get; init; } = string.Empty;

    public bool IsAdmin { get; init; }

    /// <summary>Artı: ev arkadaşları bana borçlu. Eksi: ben borçluyum.</summary>
    public decimal MyBalance { get; init; }

    /// <summary>Borç sadeleştirmeye göre benim yapmam ya da almam gereken ödemeler.</summary>
    public List<NamedTransfer> MyTransfers { get; init; } = new();

    public decimal HouseSpentThisMonth { get; init; }

    public decimal MySpentShareThisMonth { get; init; }

    public List<UpcomingTask> MyUpcomingTasks { get; init; } = new();

    /// <summary>Son tarihi geçmiş ve hâlâ yapılmamış görevlerim.</summary>
    public int MyOverdueTaskCount { get; init; }

    public List<string> LowStockItems { get; init; } = new();

    public int OpenShoppingItemCount { get; init; }

    public int OpenPostCount { get; init; }

    public List<RecentPost> RecentPosts { get; init; } = new();

    /// <summary>Kayıtlı son ayın Ev Uyum Skorum (henüz hesaplanmadıysa null).</summary>
    public decimal? MyLastScore { get; init; }

    public string? LastScorePeriod { get; init; }

    /// <summary>Onay bekleyen fiş sayısı (fotoğrafı yüklenmiş ama gidere dönüşmemiş).</summary>
    public int PendingReceiptCount { get; init; }

    /// <summary>Bana gelen ve onay bekleyen ödemeler.</summary>
    public int PaymentsAwaitingMyConfirmation { get; init; }
}

public record NamedTransfer(int FromUserId, string FromName, int ToUserId, string ToName, decimal Amount);

public record UpcomingTask(int AssignmentId, string TaskName, DateTime DueDate, bool IsOverdue);

public record RecentPost(int PostId, string Type, string Title, string AuthorName, DateTime CreatedAt, string Status);
