namespace CoHome.Business.Reports;

/// <summary>Raporu bir dosya biçimine çevirir. Bugün PDF var; ileride Excel gibi başka biçimler eklenebilir.</summary>
public interface IReportExporter
{
    /// <summary>Kaydet penceresinde kullanılacak uzantı, ör. ".pdf".</summary>
    string FileExtension { get; }

    /// <summary>Kaydet penceresindeki filtre, ör. "PDF dosyası (*.pdf)|*.pdf".</summary>
    string FileFilter { get; }

    byte[] Export(MonthlyReport report);

    /// <summary>Önerilen dosya adı, ör. "CoHome-Rapor-2026-11.pdf".</summary>
    string SuggestFileName(MonthlyReport report) => $"CoHome-Rapor-{report.Year}-{report.Month:00}{FileExtension}";
}
