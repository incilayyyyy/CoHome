using System.Text;
using CoHome.Business.Models;
using CoHome.Business.Reports;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Modules;

/// <summary>Aylık rapor (önizleme + PDF) ve Ev Uyum Skorları.</summary>
public class ReportsModule : ModuleBase
{
    private readonly DateTimePicker _month = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "MMMM yyyy", ShowUpDown = true, Width = 150 };
    private readonly CheckBox _withAi = new() { Text = "Yapay zeka yorumu ekle", AutoSize = true, Checked = true, Margin = new Padding(8, 7, 3, 3) };
    private readonly TextBox _preview = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, BackColor = Color.White, Font = new Font("Consolas", 10F), BorderStyle = BorderStyle.None };
    private readonly DataGridView _scores = Ui.Grid();
    private readonly DataGridView _history = Ui.Grid();
    private readonly Button _pdfButton;
    private readonly IReportExporter _exporter = new PdfReportExporter();
    private MonthlyReport? _report;

    public override string Title => "Rapor ve uyum skoru";

    public ReportsModule()
    {
        Ui.AddColumn(_scores, "Sakin", nameof(ScoreRow.Name), 120);
        Ui.AddColumn(_scores, "Skor", nameof(ScoreRow.Score), 50, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_scores, "Görev", nameof(ScoreRow.Tasks), 70);

        Ui.AddColumn(_history, "Ay", nameof(HistoryRow.Period), 70);
        Ui.AddColumn(_history, "Sakin", nameof(HistoryRow.Name), 100);
        Ui.AddColumn(_history, "Ödeme", nameof(HistoryRow.Payment), 45, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_history, "Görev", nameof(HistoryRow.Task), 45, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_history, "Stok", nameof(HistoryRow.Stock), 45, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_history, "Toplam", nameof(HistoryRow.Total), 50, DataGridViewContentAlignment.MiddleRight);

        _pdfButton = Ui.Button("PDF olarak kaydet", async (_, _) => await SavePdfAsync(), primary: true);
        _pdfButton.Enabled = false;

        var right = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        right.Controls.Add(Ui.Card("Bu ayın skorları", _scores), 0, 0);
        right.Controls.Add(Ui.Card("Skor geçmişi (ödeme 40, görev 40, stok 20 puan)", _history), 0, 1);

        var layout = new TableLayoutPanel { ColumnCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(Ui.Card("Rapor önizleme", _preview), 0, 0);
        layout.Controls.Add(right, 1, 0);

        var toolbar = BuildLayout(layout);
        toolbar.Controls.Add(Ui.Text("Ay:"));
        toolbar.Controls.Add(_month);
        toolbar.Controls.Add(Ui.Button("Raporu oluştur", async (_, _) => await BuildReportAsync(), primary: true));
        toolbar.Controls.Add(_pdfButton);
        toolbar.Controls.Add(_withAi);

        // Varsayılan: geçen ay (biten ayın raporu)
        _month.Value = DateTime.Today.AddMonths(-1);
        _month.MaxDate = DateTime.Today;
    }

    protected override async Task LoadDataAsync()
    {
        await using var scope = Services.CreateScope();
        var history = await scope.Scores.GetScoreHistoryAsync(Me);
        Ui.Bind(_history, history.OrderByDescending(h => h.Year).ThenByDescending(h => h.Month).ThenByDescending(h => h.TotalScore)
            .Select(h => new HistoryRow(DisplayText.MonthName(h.Year, h.Month), h.User?.FullName ?? "-",
                Format.Number(Math.Round(h.PaymentScore * 40, 1)), Format.Number(Math.Round(h.TaskScore * 40, 1)),
                Format.Number(Math.Round(h.StockScore * 20, 1)), Format.Number(h.TotalScore))));

        if (_report is null)
            _preview.Text = "Ay seçip \"Raporu oluştur\" düğmesine basın. Rapor oluşturulurken o ayın uyum skorları da hesaplanır.";
    }

    private async Task BuildReportAsync()
    {
        _pdfButton.Enabled = false;
        _preview.Text = _withAi.Checked ? "Rapor hazırlanıyor, yapay zeka yorumu ekleniyor..." : "Rapor hazırlanıyor...";

        MonthlyReport? report = null;
        var ok = await WithServicesAsync(async s =>
            report = await s.Reports.BuildMonthlyReportAsync(Me, _month.Value.Year, _month.Value.Month, _withAi.Checked));
        if (!ok || report is null)
        {
            _preview.Text = string.Empty;
            return;
        }

        _report = report;
        _preview.Text = Describe(report);
        Ui.Bind(_scores, report.Residents.OrderByDescending(r => r.HarmonyScore).Select(r => new ScoreRow(r.FullName,
            r.HarmonyScore is decimal sc ? Format.Number(sc) : "-", $"{r.TasksOnTime}/{r.TasksAssigned} zamanında")));
        _pdfButton.Enabled = true;
        await ReloadAsync();

        if (report.AiError is not null)
            Ui.Warn(FindForm(), "Rapor yapay zeka yorumu olmadan oluşturuldu:\n\n" + report.AiError);
    }

    private static string Describe(MonthlyReport r)
    {
        var b = new StringBuilder();
        b.AppendLine($"{r.HouseName.ToUpper(Format.Turkish)} - {r.PeriodName} raporu");
        b.AppendLine(new string('=', 60));
        b.AppendLine($"Toplam harcama : {Format.Money(r.TotalSpent)} ({r.ExpenseCount} gider)");
        if (r.ChangeFromPreviousMonthPercent is decimal change)
            b.AppendLine($"Önceki aya göre: {(change >= 0 ? "+" : "")}{Format.Number(change)}%");
        if (r.HouseAverageScore is decimal avg)
            b.AppendLine($"Ev ortalama uyum skoru: {Format.Number(avg)} / 100");

        if (r.HasAiSummary)
        {
            b.AppendLine();
            b.AppendLine("AYIN ÖZETİ (yapay zeka)");
            b.AppendLine(r.AiSummary);
            if (!string.IsNullOrWhiteSpace(r.AiAdvice))
                b.AppendLine("Öneri: " + r.AiAdvice);
        }

        b.AppendLine();
        b.AppendLine("KİŞİ BAZINDA");
        b.AppendLine($"{"Sakin",-18}{"Ödediği",14}{"Payı",14}{"Bakiye",14}{"Skor",7}");
        foreach (var p in r.Residents)
            b.AppendLine($"{Cut(p.FullName, 17),-18}{Format.Money(p.Paid),14}{Format.Money(p.Share),14}{Format.Balance(p.BalanceAtMonthEnd),14}{(p.HarmonyScore is decimal s ? Format.Number(s) : "-"),7}");

        b.AppendLine();
        b.AppendLine("KATEGORİLER");
        foreach (var c in r.Categories)
            b.AppendLine($"{Cut(c.Category, 17),-18}{Format.Money(c.Amount),14}  %{Format.Number(c.Percent)}");

        b.AppendLine();
        b.AppendLine("ÖNERİLEN ÖDEMELER");
        if (r.Transfers.Count == 0)
            b.AppendLine("Ay sonunda kimsenin borcu yok.");
        foreach (var t in r.Transfers)
            b.AppendLine($"{t.From} → {t.To}: {Format.Money(t.Amount)}");

        if (r.LowStockItems.Count > 0)
        {
            b.AppendLine();
            b.AppendLine("AZALAN STOK: " + string.Join(", ", r.LowStockItems));
        }

        b.AppendLine();
        b.AppendLine("Giderlerin ve görevlerin tam listesi PDF raporda yer alır.");
        return b.ToString().Replace("\n", "\r\n").Replace("\r\r\n", "\r\n");
    }

    private static string Cut(string text, int length) => text.Length <= length ? text : text[..(length - 1)] + "…";

    private async Task SavePdfAsync()
    {
        if (_report is null)
            return;

        using var dialog = new SaveFileDialog { Filter = _exporter.FileFilter, FileName = _exporter.SuggestFileName(_report) };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        var report = _report;
        if (await RunAsync(async () => await File.WriteAllBytesAsync(dialog.FileName, await Task.Run(() => _exporter.Export(report)))))
        {
            if (Ui.Confirm(FindForm(), "PDF kaydedildi. Şimdi açılsın mı?"))
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
        }
    }

    private record ScoreRow(string Name, string Score, string Tasks);
    private record HistoryRow(string Period, string Name, string Payment, string Task, string Stock, string Total);
}
