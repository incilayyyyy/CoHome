using CoHome.AI.Clients;
using CoHome.AI.Core;
using CoHome.AI.Mediation;
using CoHome.AI.Reports;

namespace CoHome.Tests.AI;

public class ReportSummarizerTests
{
    private static ReportSummaryInput Input() => new()
    {
        PeriodName = "Kasım 2026",
        TotalSpent = 1940m,
        PreviousMonthTotal = 1500m,
        CategoryTotals = new Dictionary<string, decimal> { ["Faturalar"] = 1200m, ["Market"] = 740m },
        Residents =
        [
            new ResidentMonthStats(1, "Ayşe Yılmaz", 1060m, 530m, 330m, 1, 1, 0, 0, 100m),
            new ResidentMonthStats(4, "Deniz Arslan", 0m, 470m, -270m, 1, 1, 0, 0, 77.04m)
        ],
        LowStockItems = ["Tuvalet kağıdı"]
    };

    [Fact]
    public void Prompt_ContainsNumbersButNoNames()
    {
        var input = Input();
        var prompt = AiReportSummarizer.BuildPrompt(input,
            new Anonymizer(input.Residents.Select(r => new ResidentTaskStats(r.UserId, r.FullName, 0, 0, 0, 0))));

        Assert.DoesNotContain("Ayşe", prompt);
        Assert.DoesNotContain("Deniz", prompt);
        Assert.Contains("Sakin B", prompt);
        Assert.Contains("1.940,00 TRY", prompt);
        Assert.Contains("Önceki ay", prompt);
        Assert.Contains("Tuvalet kağıdı", prompt);
    }

    [Fact]
    public async Task Labels_InAnswer_AreRestoredToRealNames()
    {
        var fake = new FakeAiClient();
        fake.SetResponse(AiFeature.ReportSummary, """{ "summary": "Sakin B'nin 270 TL borcu var.", "advice": "Sakin B ay başında ödesin." }""");

        var summary = await new AiReportSummarizer(fake).SummarizeAsync(Input());

        Assert.Equal("Deniz Arslan'nin 270 TL borcu var.", summary.Summary);
        Assert.Equal("Deniz Arslan ay başında ödesin.", summary.Advice);
        Assert.Equal("Demo/demo-mode", summary.ModelName);
    }

    [Fact]
    public async Task EmptySummary_Throws()
    {
        var fake = new FakeAiClient();
        fake.SetResponse(AiFeature.ReportSummary, """{ "summary": "", "advice": "x" }""");

        await Assert.ThrowsAsync<AiServiceException>(() => new AiReportSummarizer(fake).SummarizeAsync(Input()));
    }
}
