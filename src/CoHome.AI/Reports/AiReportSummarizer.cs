using System.Globalization;
using System.Text;
using CoHome.AI.Core;
using CoHome.AI.Mediation;

namespace CoHome.AI.Reports;

/// <summary>
/// Aylık raporun başına konan kısa yorum. Arabulucudaki gibi isimler modele "Sakin A, B..." olarak gider,
/// yanıt gelince gerçek isimlere çevrilir.
/// </summary>
public class AiReportSummarizer : IReportSummarizer
{
    private const string SystemPrompt = """
        Sen bir öğrenci evinin aylık raporunu yorumlayan yardımcısın.
        Kurallar:
        - Yalnızca verilen sayılara dayan; sayı uydurma, verilmeyen bir bilgiyi varsayma.
        - Kimseyi suçlama; olumlu ve yapıcı bir dil kullan.
        - Kişilere yalnızca verilen etiketlerle (Sakin A, Sakin B...) değin. Türkçe yaz.
        YALNIZCA şu şemaya uyan JSON döndür:
        {
          "summary": "ayın 2-4 cümlelik özeti (harcama, görevler, borç durumu)",
          "advice": "gelecek ay için tek, uygulanabilir bir öneri"
        }
        """;

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IAiClient _client;

    public AiReportSummarizer(IAiClient client)
    {
        _client = client;
    }

    public async Task<ReportSummary> SummarizeAsync(ReportSummaryInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var anonymizer = new Anonymizer(input.Residents.Select(r => new ResidentTaskStats(r.UserId, r.FullName, 0, 0, 0, 0)));

        var request = new AiRequest
        {
            Feature = AiFeature.ReportSummary,
            SystemPrompt = SystemPrompt,
            UserPrompt = BuildPrompt(input, anonymizer),
            ExpectJson = true
        };

        var (dto, response) = await _client.SendForJsonAsync<ReportSummaryDto>(request, cancellationToken);

        if (string.IsNullOrWhiteSpace(dto.Summary))
            throw new AiServiceException("Yapay zeka rapor özeti döndürmedi.");

        return new ReportSummary
        {
            Summary = anonymizer.Restore(dto.Summary.Trim()),
            Advice = anonymizer.Restore(dto.Advice?.Trim() ?? string.Empty),
            ModelName = $"{response.Provider}/{response.Model}"
        };
    }

    internal static string BuildPrompt(ReportSummaryInput input, Anonymizer anonymizer)
    {
        string Money(decimal value) => $"{value.ToString("N2", Turkish)} {input.Currency}";

        var builder = new StringBuilder();
        builder.AppendLine($"Dönem: {input.PeriodName}");
        builder.AppendLine($"Toplam harcama: {Money(input.TotalSpent)}");
        if (input.PreviousMonthTotal is decimal previous)
            builder.AppendLine($"Önceki ay toplam harcama: {Money(previous)}");

        builder.AppendLine("Kategorilere göre harcama:");
        foreach (var (category, amount) in input.CategoryTotals.OrderByDescending(c => c.Value))
            builder.AppendLine($"- {category}: {Money(amount)}");

        builder.AppendLine();
        builder.AppendLine("Sakinler (ödediği / payına düşen / ay sonu bakiyesi; artı bakiye alacaklı demektir):");
        foreach (var r in input.Residents)
        {
            var score = r.HarmonyScore is decimal s ? $", uyum skoru {s.ToString("0", Turkish)}/100" : string.Empty;
            builder.AppendLine($"- {anonymizer.LabelOf(r.UserId)}: ödedi {Money(r.Paid)}, payı {Money(r.Share)}, bakiye {Money(r.BalanceAtMonthEnd)}; " +
                               $"{r.TasksAssigned} görev, {r.TasksOnTime} zamanında, {r.TasksLate} geç, {r.TasksMissed} yapılmadı{score}.");
        }

        builder.AppendLine();
        builder.AppendLine(input.LowStockItems.Count == 0
            ? "Azalan stok yok."
            : $"Azalan stok: {string.Join(", ", input.LowStockItems)}");

        return builder.ToString();
    }

    private class ReportSummaryDto
    {
        public string? Summary { get; set; }
        public string? Advice { get; set; }
    }
}
