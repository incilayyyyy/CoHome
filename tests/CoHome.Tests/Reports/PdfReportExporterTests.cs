using System.Text;
using CoHome.Business.Reports;

namespace CoHome.Tests.Reports;

public class PdfReportExporterTests
{
    private static MonthlyReport SampleReport(bool withAi) => new()
    {
        HouseName = "Moda Öğrenci Evi",
        HouseAddress = "Kadıköy/İstanbul",
        Year = 2026,
        Month = 11,
        PeriodName = "Kasım 2026",
        GeneratedAt = new DateTime(2026, 12, 1, 10, 0, 0),
        GeneratedBy = "Ayşe Yılmaz",
        TotalSpent = 1940m,
        ExpenseCount = 1,
        Categories = { new CategoryTotal("Faturalar", 1940m, 100m) },
        Expenses = { new ReportExpenseLine(new DateTime(2026, 11, 10), "Elektrik faturası", "Faturalar", "Ayşe Yılmaz", 1940m, "Eşit") },
        Residents = { new ReportResidentLine(1, "Ayşe Yılmaz", 1940m, 485m, 1455m, 1, 1, 0, 0, 100m) },
        Transfers = { new ReportTransferLine("Çağrı Işık", "Ayşe Yılmaz", 485m) },
        Tasks = { new ReportTaskLine(new DateTime(2026, 11, 24), "Çöpleri çıkarma", "Ayşe Yılmaz", "Zamanında yapıldı") },
        LowStockItems = { "Tuvalet kağıdı (6/8 rulo)" },
        AiSummary = withAi ? "Bu ay harcamalar dengeliydi." : null,
        AiAdvice = withAi ? "Faturaları ay başında girin." : null,
        AiModelName = withAi ? "Demo/demo-mode" : null
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Export_ProducesPdf(bool withAi)
    {
        var bytes = new PdfReportExporter().Export(SampleReport(withAi));

        Assert.True(bytes.Length > 1000);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(bytes, 0, 4));
    }

    [Fact]
    public void Export_EmptyReport_DoesNotThrow()
    {
        var bytes = new PdfReportExporter().Export(new MonthlyReport { HouseName = "Boş ev", PeriodName = "Ekim 2026", Year = 2026, Month = 10 });

        Assert.Equal("%PDF", Encoding.ASCII.GetString(bytes, 0, 4));
    }

    [Fact]
    public void SuggestedFileName_ContainsPeriod()
    {
        IReportExporter exporter = new PdfReportExporter();

        Assert.Equal("CoHome-Rapor-2026-11.pdf", exporter.SuggestFileName(SampleReport(false)));
    }
}
