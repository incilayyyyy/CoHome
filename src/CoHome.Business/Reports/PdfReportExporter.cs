using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CoHome.Business.Reports;

/// <summary>
/// Aylık raporu A4 PDF'e çevirir (QuestPDF, Community lisansı: öğrenci ve açık kaynak projelerde ücretsiz).
/// </summary>
public class PdfReportExporter : IReportExporter
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private const string Primary = "#2E5E8C";
    private const string Muted = "#6B7280";
    private const string Border = "#D1D5DB";
    private const string HeaderBackground = "#EEF3F8";
    private const string Positive = "#15803D";
    private const string Negative = "#B91C1C";

    static PdfReportExporter()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public string FileExtension => ".pdf";

    public string FileFilter => "PDF dosyası (*.pdf)|*.pdf";

    public byte[] Export(MonthlyReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(t => t.FontSize(9.5f));

                page.Header().Element(c => ComposeHeader(c, report));
                page.Content().PaddingVertical(10).Element(c => ComposeContent(c, report));
                page.Footer().AlignCenter().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(8).FontColor(Muted));
                    t.Span($"CoHome · {report.GeneratedAt.ToString("dd.MM.yyyy HH:mm", Turkish)} · {report.GeneratedBy} · Sayfa ");
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static void ComposeHeader(IContainer container, MonthlyReport report)
    {
        container.BorderBottom(1.5f).BorderColor(Primary).PaddingBottom(6).Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text(report.HouseName).FontSize(16).Bold().FontColor(Primary);
                if (!string.IsNullOrWhiteSpace(report.HouseAddress))
                    col.Item().Text(report.HouseAddress).FontSize(8.5f).FontColor(Muted);
            });
            row.ConstantItem(170).AlignRight().Column(col =>
            {
                col.Item().AlignRight().Text("Aylık Ev Raporu").FontSize(12).SemiBold();
                col.Item().AlignRight().Text(report.PeriodName).FontSize(11).FontColor(Muted);
            });
        });
    }

    private void ComposeContent(IContainer container, MonthlyReport report)
    {
        container.Column(col =>
        {
            col.Spacing(12);

            col.Item().Element(c => ComposeKeyFigures(c, report));

            if (report.HasAiSummary)
                col.Item().Element(c => ComposeAiSummary(c, report));

            col.Item().Element(c => Section(c, "Kişi bazında durum", inner => ComposeResidents(inner, report)));
            col.Item().Element(c => Section(c, "Kategorilere göre harcama", inner => ComposeCategories(inner, report)));
            col.Item().Element(c => Section(c, "Önerilen ödemeler (borç sadeleştirme)", inner => ComposeTransfers(inner, report)));
            col.Item().Element(c => Section(c, $"Giderler ({report.ExpenseCount})", inner => ComposeExpenses(inner, report)));
            col.Item().Element(c => Section(c, $"Görevler ({report.Tasks.Count})", inner => ComposeTasks(inner, report)));

            if (report.LowStockItems.Count > 0)
                col.Item().Element(c => Section(c, "Azalan stok", inner =>
                    inner.Text(string.Join(" · ", report.LowStockItems))));
        });
    }

    private void ComposeKeyFigures(IContainer container, MonthlyReport report)
    {
        var change = report.ChangeFromPreviousMonthPercent is decimal p
            ? $"Önceki aya göre {(p >= 0 ? "+" : "")}{p.ToString("0.#", Turkish)}%"
            : "Önceki ay verisi yok";

        container.Row(row =>
        {
            row.Spacing(8);
            KeyFigure(row.RelativeItem(), "Toplam harcama", Money(report, report.TotalSpent), change);
            KeyFigure(row.RelativeItem(), "Gider sayısı", report.ExpenseCount.ToString(Turkish), $"{report.Categories.Count} kategori");
            KeyFigure(row.RelativeItem(), "Ev ortalama uyum skoru",
                report.HouseAverageScore is decimal s ? $"{s.ToString("0.#", Turkish)} / 100" : "-", "Ödeme, görev ve stok");
            KeyFigure(row.RelativeItem(), "Önerilen ödeme", report.Transfers.Count.ToString(Turkish),
                report.Transfers.Count == 0 ? "Hesaplar kapalı" : "Borçları kapatmak için");
        });
    }

    private static void KeyFigure(IContainer container, string title, string value, string note)
    {
        container.Border(1).BorderColor(Border).Background(HeaderBackground).Padding(8).Column(col =>
        {
            col.Item().Text(title).FontSize(8).FontColor(Muted);
            col.Item().Text(value).FontSize(13).Bold();
            col.Item().Text(note).FontSize(7.5f).FontColor(Muted);
        });
    }

    private static void ComposeAiSummary(IContainer container, MonthlyReport report)
    {
        container.BorderLeft(3).BorderColor(Primary).Background("#F7F9FC").Padding(8).Column(col =>
        {
            col.Spacing(3);
            col.Item().Text("Ayın özeti").SemiBold().FontColor(Primary);
            col.Item().Text(report.AiSummary!);
            if (!string.IsNullOrWhiteSpace(report.AiAdvice))
                col.Item().Text(t =>
                {
                    t.Span("Öneri: ").SemiBold();
                    t.Span(report.AiAdvice);
                });
            col.Item().Text($"Yapay zeka tarafından yazılmıştır ({report.AiModelName}); kişilerin adları modele gönderilmemiştir.")
                .FontSize(7).Italic().FontColor(Muted);
        });
    }

    private static void Section(IContainer container, string title, Action<IContainer> content)
    {
        // Başlık sayfanın en altında tek başına kalmasın: yer azsa bölüm yeni sayfadan başlar.
        container.EnsureSpace(60).Column(col =>
        {
            col.Item().PaddingBottom(4).Text(title).FontSize(11).SemiBold().FontColor(Primary);
            col.Item().Element(c => content(c));
        });
    }

    private void ComposeResidents(IContainer container, MonthlyReport report)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.RelativeColumn(2.2f);
                c.RelativeColumn();
                c.RelativeColumn();
                c.RelativeColumn();
                c.RelativeColumn(1.4f);
                c.RelativeColumn(0.8f);
            });

            HeaderRow(table, "Sakin", "Ödediği", "Payı", "Ay sonu bakiye", "Görev (zamanında/geç/yapılmadı)", "Skor");

            foreach (var r in report.Residents)
            {
                Cell(table).Text(r.FullName);
                Cell(table).AlignRight().Text(Money(report, r.Paid));
                Cell(table).AlignRight().Text(Money(report, r.Share));
                Cell(table).AlignRight().Text(Money(report, r.BalanceAtMonthEnd))
                    .FontColor(r.BalanceAtMonthEnd > 0 ? Positive : r.BalanceAtMonthEnd < 0 ? Negative : Colors.Black);
                Cell(table).AlignCenter().Text($"{r.TasksAssigned} ({r.TasksOnTime}/{r.TasksLate}/{r.TasksMissed})");
                Cell(table).AlignRight().Text(r.HarmonyScore is decimal s ? s.ToString("0.#", Turkish) : "-").SemiBold();
            }
        });
    }

    private static void ComposeCategories(IContainer container, MonthlyReport report)
    {
        if (report.Categories.Count == 0)
        {
            container.Text("Bu ay gider kaydı yok.").FontColor(Muted);
            return;
        }

        container.Column(col =>
        {
            col.Spacing(3);
            foreach (var category in report.Categories)
            {
                col.Item().Row(row =>
                {
                    row.ConstantItem(110).Text(category.Category);
                    // Yüzdeye göre yatay çubuk
                    var filled = (float)Math.Max(category.Percent, 0.5m);
                    row.RelativeItem().PaddingVertical(2).Row(bar =>
                    {
                        bar.RelativeItem(filled).Height(8).Background(Primary);
                        if (filled < 100)
                            bar.RelativeItem(100 - filled).Height(8).Background("#E5E7EB");
                    });
                    row.ConstantItem(120).AlignRight()
                        .Text($"{Money(report, category.Amount)}  (%{category.Percent.ToString("0.#", Turkish)})");
                });
            }
        });
    }

    private static void ComposeTransfers(IContainer container, MonthlyReport report)
    {
        if (report.Transfers.Count == 0)
        {
            container.Text("Ay sonunda kimsenin kimseye borcu yok.").FontColor(Muted);
            return;
        }

        container.Column(col =>
        {
            col.Spacing(2);
            foreach (var t in report.Transfers)
                col.Item().Text(text =>
                {
                    text.Span(t.From).SemiBold();
                    text.Span(" → ");
                    text.Span(t.To).SemiBold();
                    text.Span($": {Money(report, t.Amount)}");
                });
            col.Item().PaddingTop(2).Text("Herkes yalnızca bu ödemeleri yaparsa tüm borçlar kapanır.").FontSize(8).FontColor(Muted);
        });
    }

    private static void ComposeExpenses(IContainer container, MonthlyReport report)
    {
        if (report.Expenses.Count == 0)
        {
            container.Text("Bu ay gider kaydı yok.").FontColor(Muted);
            return;
        }

        container.Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.ConstantColumn(58);
                c.RelativeColumn(3);
                c.RelativeColumn(1.3f);
                c.RelativeColumn(1.6f);
                c.RelativeColumn(1.1f);
                c.RelativeColumn(1.2f);
            });

            HeaderRow(table, "Tarih", "Açıklama", "Kategori", "Ödeyen", "Bölüşüm", "Tutar");

            foreach (var e in report.Expenses)
            {
                Cell(table).Text(e.Date.ToString("dd.MM.yyyy", Turkish));
                Cell(table).Text(e.Title);
                Cell(table).Text(e.Category);
                Cell(table).Text(e.PaidBy);
                Cell(table).Text(e.SplitMethod);
                Cell(table).AlignRight().Text(Money(report, e.Amount));
            }

            table.Footer(f =>
            {
                f.Cell().ColumnSpan(5).PaddingVertical(4).AlignRight().Text("Toplam").SemiBold();
                f.Cell().PaddingVertical(4).AlignRight().Text(Money(report, report.TotalSpent)).SemiBold();
            });
        });
    }

    private static void ComposeTasks(IContainer container, MonthlyReport report)
    {
        if (report.Tasks.Count == 0)
        {
            container.Text("Bu ay görev ataması yok.").FontColor(Muted);
            return;
        }

        container.Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.ConstantColumn(58);
                c.RelativeColumn(2);
                c.RelativeColumn(2);
                c.RelativeColumn(1.5f);
            });

            HeaderRow(table, "Son tarih", "Görev", "Sorumlu", "Durum");

            foreach (var t in report.Tasks)
            {
                Cell(table).Text(t.DueDate.ToString("dd.MM.yyyy", Turkish));
                Cell(table).Text(t.TaskName);
                Cell(table).Text(t.AssignedTo);
                Cell(table).Text(t.Status).FontColor(t.Status is "Geç yapıldı" or "Yapılmadı" ? Negative : Colors.Black);
            }
        });
    }

    private static void HeaderRow(TableDescriptor table, params string[] titles)
    {
        table.Header(header =>
        {
            foreach (var title in titles)
                header.Cell().Background(HeaderBackground).BorderBottom(1).BorderColor(Border)
                    .PaddingVertical(4).PaddingHorizontal(3).Text(title).FontSize(8.5f).SemiBold();
        });
    }

    private static IContainer Cell(TableDescriptor table) =>
        table.Cell().BorderBottom(0.5f).BorderColor(Border).PaddingVertical(3).PaddingHorizontal(3);

    private static string Money(MonthlyReport report, decimal value) =>
        report.Currency == "TRY" ? $"{value.ToString("N2", Turkish)} TL" : $"{value.ToString("N2", Turkish)} {report.Currency}";
}
