using CoHome.AI.Mediation;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Forms;

/// <summary>
/// Yapay zeka arabulucu: şikayet ve son 30 günün görev kayıtları anonim olarak modele gönderilir,
/// tarafsız özet ve öneri gösterilir. Önerilen görev değişikliklerini yalnızca ev yöneticisi uygular.
/// </summary>
public class MediationForm : Form
{
    private readonly int _complaintId;
    private readonly TextBox _output = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.White, Font = new Font("Segoe UI", 10.5F) };
    private readonly Button _askButton;
    private readonly Button _applyButton;
    private int? _resultId;

    public MediationForm(int complaintId, string title)
    {
        _complaintId = complaintId;
        Text = $"Arabulucu: {title}";
        Font = Theme.Base;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(760, 560);
        ShowInTaskbar = false;
        BackColor = Color.White;
        Padding = new Padding(16);

        _askButton = Ui.Button("Arabulucuya sor", async (_, _) => await AskAsync(), primary: true);
        _applyButton = Ui.Button("Önerilen görev değişikliklerini uygula", async (_, _) => await ApplyAsync(), primary: true);
        _applyButton.Enabled = false;
        _applyButton.Visible = AppHost.Session.IsAdmin;

        var top = new Label
        {
            Dock = DockStyle.Top, Height = 48, ForeColor = Theme.TextMuted,
            Text = "Şikayet ve son 30 günün görev kayıtları yapay zekaya gönderilir. Kişilerin adları \"Sakin A, Sakin B\" olarak gizlenir; yanıt gelince gerçek adlara çevrilir."
        };
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        bottom.Controls.Add(Ui.Button("Kapat", (_, _) => Close()));
        bottom.Controls.Add(_applyButton);
        bottom.Controls.Add(_askButton);

        Controls.Add(_output);
        Controls.Add(bottom);
        Controls.Add(top);

        Shown += async (_, _) => await LoadPreviousAsync();
    }

    private static int Me => AppHost.Session.RequireUserId();

    private async Task LoadPreviousAsync()
    {
        try
        {
            await using var scope = AppHost.Services.CreateScope();
            var previous = (await scope.Mediation.GetResultsAsync(Me, _complaintId)).OrderByDescending(r => r.CreatedAt).FirstOrDefault();
            if (previous is not null)
            {
                _output.Text = $"Son arabuluculuk ({Format.DateTime(previous.CreatedAt)}, {previous.ModelName}):\r\n\r\n{previous.Summary}" +
                               (previous.IsApplied ? $"\r\n\r\nÖneri {Format.DateTime(previous.AppliedAt!.Value)} tarihinde uygulandı." : string.Empty);
                _resultId = previous.IsApplied ? null : previous.Id;
                _applyButton.Enabled = _resultId is not null;
            }
            else
            {
                _output.Text = "Bu şikayet için henüz arabulucuya sorulmadı.";
            }
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(this, ex);
        }
    }

    private async Task AskAsync()
    {
        _askButton.Enabled = false;
        UseWaitCursor = true;
        _output.Text = "Arabulucu düşünüyor...";
        try
        {
            await using var scope = AppHost.Services.CreateScope();
            var (result, outcome) = await scope.Mediation.AskAsync(Me, _complaintId);
            _resultId = result.Id;
            _output.Text = Describe(outcome);
            _applyButton.Enabled = outcome.Actions.Count > 0;
        }
        catch (Exception ex)
        {
            _output.Text = string.Empty;
            ErrorHandler.Show(this, ex);
        }
        finally
        {
            UseWaitCursor = false;
            _askButton.Enabled = true;
        }
    }

    private static string Describe(MediationOutcome outcome)
    {
        var lines = new List<string> { "ÖZET", outcome.Summary, "" };
        if (outcome.Facts.Count > 0)
        {
            lines.Add("KAYITLARDAN ÇIKANLAR");
            lines.AddRange(outcome.Facts.Select(f => "• " + f));
            lines.Add("");
        }
        lines.Add("ÖNERİ");
        lines.Add(outcome.Suggestion);
        if (outcome.Actions.Count > 0)
        {
            lines.Add("");
            lines.Add($"Uygulanabilir {outcome.Actions.Count} görev değişikliği önerildi. Ev yöneticisi tek tıkla uygulayabilir.");
        }
        lines.Add("");
        lines.Add($"({outcome.ModelName})");
        return string.Join("\r\n", lines);
    }

    private async Task ApplyAsync()
    {
        if (_resultId is not int id || !Ui.Confirm(this, "Önerilen görev atamaları uygulansın mı?"))
            return;
        try
        {
            await using var scope = AppHost.Services.CreateScope();
            var count = await scope.Mediation.ApplyAsync(Me, id);
            Ui.Info(this, $"{count} görev değişikliği uygulandı.");
            _applyButton.Enabled = false;
            _resultId = null;
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(this, ex);
        }
    }
}
