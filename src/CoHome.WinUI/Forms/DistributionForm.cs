using CoHome.Business.Distribution;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Forms;

/// <summary>
/// Akıllı dağıtım sihirbazı: strateji seçilir, haftanın görevleri müsaitlik ve geçmiş yüke göre önerilir,
/// yönetici öneriyi inceleyip uygular. Strateji değiştirilip sonuçlar karşılaştırılabilir.
/// </summary>
public class DistributionForm : Form
{
    private readonly DateTime _weekStart;
    private readonly ComboBox _strategy = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
    private readonly DataGridView _proposals = Ui.Grid();
    private readonly DataGridView _load = Ui.Grid();
    private readonly Label _unassigned = new() { Dock = DockStyle.Bottom, Height = 44, ForeColor = Theme.Warning };
    private readonly Button _applyButton;
    private Dictionary<int, string> _names = new();
    private DistributionResult? _result;
    private IReadOnlyList<ITaskDistributionStrategy> _strategies = Array.Empty<ITaskDistributionStrategy>();

    public DistributionForm(DateTime weekStart)
    {
        _weekStart = weekStart;
        Text = $"Akıllı görev dağıtımı: {Format.Date(weekStart)} haftası";
        Font = Theme.Base;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(920, 600);
        ShowInTaskbar = false;
        BackColor = Color.White;
        Padding = new Padding(16);

        Ui.AddColumn(_proposals, "Tarih", "Date", 60);
        Ui.AddColumn(_proposals, "Gün", "Day", 60);
        Ui.AddColumn(_proposals, "Görev", "Task", 120);
        Ui.AddColumn(_proposals, "Puan", "Points", 40, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_proposals, "Önerilen kişi", "Person", 110);
        Ui.AddColumn(_load, "Sakin", "Person", 120);
        Ui.AddColumn(_load, "Toplam yük", "Load", 60, DataGridViewContentAlignment.MiddleRight);

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        top.Controls.Add(Ui.Text("Yöntem:"));
        top.Controls.Add(_strategy);
        top.Controls.Add(Ui.Button("Öner", async (_, _) => await ProposeAsync(), primary: true));
        top.Controls.Add(new Label
        {
            AutoSize = true, ForeColor = Theme.TextMuted, Font = Theme.Small, Margin = new Padding(8, 4, 3, 3), MaximumSize = new Size(420, 0),
            Text = "Adil dağıtım: görev en düşük yüklü müsait kişiye verilir (son 4 hafta ağırlıklı). Aynı görev aynı kişiye üç hafta üst üste verilmez."
        });

        _applyButton = Ui.Button("Öneriyi uygula", async (_, _) => await ApplyAsync(), primary: true);
        _applyButton.Enabled = false;
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        bottom.Controls.Add(_applyButton);
        bottom.Controls.Add(Ui.Button("Kapat", (_, _) => Close()));

        var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        split.Controls.Add(Ui.Card("Öneri", _proposals), 0, 0);
        split.Controls.Add(Ui.Card("Dağıtım sonrası yük", _load), 1, 0);

        Controls.Add(split);
        Controls.Add(_unassigned);
        Controls.Add(bottom);
        Controls.Add(top);
    }

    private static int Me => AppHost.Session.RequireUserId();

    public async Task<bool> InitializeAsync()
    {
        try
        {
            await using var scope = AppHost.Services.CreateScope();
            _strategies = scope.Tasks.Strategies;
            _names = (await scope.House.GetResidentsAsync(Me)).ToDictionary(r => r.Id, r => r.FullName);
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(Owner, ex);
            return false;
        }

        foreach (var strategy in _strategies)
            _strategy.Items.Add(strategy.Name);
        if (_strategy.Items.Count > 0)
            _strategy.SelectedIndex = 0;
        return true;
    }

    private async Task ProposeAsync()
    {
        if (_strategy.SelectedIndex < 0)
            return;

        UseWaitCursor = true;
        try
        {
            await using var scope = AppHost.Services.CreateScope();
            // Strateji nesnesi yeni kapsamdan alınır (aynı sırada).
            var strategy = scope.Tasks.Strategies[_strategy.SelectedIndex];
            _result = await scope.Tasks.ProposeWeekAsync(Me, _weekStart, strategy);
            ShowResult(_result);
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(this, ex);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private void ShowResult(DistributionResult result)
    {
        string NameOf(int id) => _names.TryGetValue(id, out var n) ? n : $"#{id}";

        _proposals.DataSource = result.Assignments
            .OrderBy(a => a.Slot.DueDate).ThenBy(a => a.Slot.TaskName)
            .Select(a => new { Date = Format.Date(a.Slot.DueDate), Day = Format.DayName(a.Slot.DueDate), Task = a.Slot.TaskName,
                Points = Format.Number(a.Slot.Points), Person = NameOf(a.UserId) })
            .ToList();
        _load.DataSource = result.FinalLoad.OrderBy(l => l.Value)
            .Select(l => new { Person = NameOf(l.Key), Load = Format.Number(l.Value) })
            .ToList();

        _unassigned.Text = result.Unassigned.Count == 0
            ? string.Empty
            : "Kimse müsait olmadığı için atanamayan görevler: " +
              string.Join(", ", result.Unassigned.Select(u => $"{u.TaskName} ({Format.Date(u.DueDate)})"));
        _applyButton.Enabled = result.Assignments.Count > 0;
        if (result.Assignments.Count == 0)
            Ui.Info(this, "Bu hafta için önerilecek görev yok. Görevler zaten atanmış olabilir.");
    }

    private async Task ApplyAsync()
    {
        if (_result is null)
            return;

        try
        {
            await using var scope = AppHost.Services.CreateScope();
            var count = await scope.Tasks.ApplyProposalAsync(Me, _result.Assignments);
            Ui.Info(this, $"{count} görev atandı.");
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(this, ex);
        }
    }
}
