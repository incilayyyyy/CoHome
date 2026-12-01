using CoHome.Business.Models;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.WinUI.Common;
using CoHome.WinUI.Forms;

namespace CoHome.WinUI.Modules;

/// <summary>Görevler: haftalık çizelge, tamamlama, atama, akıllı dağıtım ve müsaitlik.</summary>
public class TasksModule : ModuleBase
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly Label _weekLabel = new() { AutoSize = true, Font = Theme.Bold, Margin = new Padding(8, 8, 8, 3) };
    private readonly CheckBox _onlyMine = new() { Text = "Yalnızca benim görevlerim", AutoSize = true, Margin = new Padding(16, 7, 3, 3) };
    private readonly Label _summary = new() { Dock = DockStyle.Bottom, Height = 32, ForeColor = Theme.TextMuted, Padding = new Padding(0, 8, 0, 0) };
    private DateTime _weekStart = StartOfWeek(DateTime.Today);

    public override string Title => "Görevler";

    public TasksModule()
    {
        Ui.AddColumn(_grid, "Tarih", nameof(AssignmentRow.Date), 60);
        Ui.AddColumn(_grid, "Gün", nameof(AssignmentRow.Day), 60);
        Ui.AddColumn(_grid, "Görev", nameof(AssignmentRow.Task), 120);
        Ui.AddColumn(_grid, "Sorumlu", nameof(AssignmentRow.Person), 100);
        Ui.AddColumn(_grid, "Puan", nameof(AssignmentRow.Points), 40, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_grid, "Durum", nameof(AssignmentRow.State), 80);
        Ui.AddColumn(_grid, "Kaynak", nameof(AssignmentRow.Source), 70);

        var content = new Panel();
        content.Controls.Add(_grid);
        content.Controls.Add(_summary);

        var toolbar = BuildLayout(content);
        toolbar.Controls.Add(Ui.Button("‹", async (_, _) => { _weekStart = _weekStart.AddDays(-7); await ReloadAsync(); }));
        toolbar.Controls.Add(_weekLabel);
        toolbar.Controls.Add(Ui.Button("›", async (_, _) => { _weekStart = _weekStart.AddDays(7); await ReloadAsync(); }));
        toolbar.Controls.Add(Ui.Button("Bu hafta", async (_, _) => { _weekStart = StartOfWeek(DateTime.Today); await ReloadAsync(); }));
        toolbar.Controls.Add(Ui.Button("Tamamladım", async (_, _) => await CompleteAsync(), primary: true));
        toolbar.Controls.Add(Ui.Button("Müsaitliğim", async (_, _) => await AvailabilityAsync()));
        if (Session.IsAdmin)
        {
            toolbar.Controls.Add(Ui.Button("Akıllı dağıtım", async (_, _) => await DistributeAsync(), primary: true));
            toolbar.Controls.Add(Ui.Button("Görev ata", async (_, _) => await AssignAsync()));
            toolbar.Controls.Add(Ui.Button("Taşı", async (_, _) => await MoveAsync()));
            toolbar.Controls.Add(Ui.Button("Atla", async (_, _) => await SkipAsync()));
        }
        toolbar.Controls.Add(_onlyMine);
        _onlyMine.CheckedChanged += async (_, _) => await ReloadAsync();
    }

    private static DateTime StartOfWeek(DateTime day) => day.Date.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    protected override async Task LoadDataAsync()
    {
        var weekEnd = _weekStart.AddDays(6);
        _weekLabel.Text = $"{Format.Date(_weekStart)} - {Format.Date(weekEnd)}";

        await using var scope = Services.CreateScope();
        var assignments = await scope.Tasks.GetAssignmentsAsync(Me, _weekStart, weekEnd.AddDays(1).AddTicks(-1),
            _onlyMine.Checked ? Session.UserId : null);
        var availabilities = await scope.Tasks.GetAvailabilitiesAsync(Me, _weekStart, weekEnd);

        var today = DateTime.Today;
        Ui.Bind(_grid, assignments.OrderBy(a => a.DueDate).ThenBy(a => a.TaskTemplate?.Name).Select(a => new AssignmentRow(
            a.Id, Format.Date(a.DueDate), Format.DayName(a.DueDate), a.TaskTemplate?.Name ?? "-", a.AssignedUser?.FullName ?? "-",
            Format.Number(a.TaskTemplate?.Points ?? 0),
            a.Status == AssignmentStatus.Planned && a.DueDate.Date < today ? "Gecikti" : DisplayText.Of(a.Status),
            a.Source == AssignmentSource.Manual ? "Elle" : "Akıllı dağıtım", a.AssignedUserId)));

        foreach (DataGridViewRow row in _grid.Rows)
        {
            var item = (AssignmentRow)row.DataBoundItem!;
            row.DefaultCellStyle.ForeColor = item.State switch
            {
                "Gecikti" or "Geç yapıldı" => Theme.Negative,
                "Zamanında yapıldı" => Theme.Positive,
                "Atlandı" => Theme.TextMuted,
                _ => Color.Black
            };
            if (item.UserId == Session.UserId)
                row.DefaultCellStyle.Font = Theme.Bold;
        }

        var away = availabilities.Select(a => $"{a.User?.FullName}: {Format.Date(a.StartDate)}-{Format.Date(a.EndDate)} ({TypeText(a.Type)})").ToList();
        _summary.Text = $"{assignments.Count} görev, {assignments.Count(a => a.Status is AssignmentStatus.Done or AssignmentStatus.Late)} tamamlandı.   " +
                        (away.Count == 0 ? "Bu hafta herkes müsait." : "Müsait olmayanlar: " + string.Join("; ", away));
    }

    internal static string TypeText(AvailabilityType type) => type switch
    {
        AvailabilityType.ExamWeek => "sınav haftası",
        AvailabilityType.Away => "evde değil",
        AvailabilityType.Busy => "yoğun",
        _ => type.ToString()
    };

    private AssignmentRow? Selected() => Ui.Selected<AssignmentRow>(_grid);

    private async Task CompleteAsync()
    {
        if (Selected() is { } row)
            await ChangeAsync(s => s.Tasks.CompleteAsync(Me, row.Id));
    }

    private async Task SkipAsync()
    {
        if (Selected() is { } row && Ui.Confirm(FindForm(), $"\"{row.Task}\" görevi bu sefer atlansın mı? Skora sayılmaz."))
            await ChangeAsync(s => s.Tasks.SkipAsync(Me, row.Id));
    }

    private async Task AssignAsync()
    {
        using var dialog = new TaskAssignForm(_weekStart);
        if (await dialog.InitializeAsync() && dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await ReloadAsync();
    }

    private async Task MoveAsync()
    {
        if (Selected() is not { } row)
            return;
        using var dialog = new TaskAssignForm(_weekStart, row.Id, row.UserId);
        if (await dialog.InitializeAsync() && dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await ReloadAsync();
    }

    private async Task DistributeAsync()
    {
        using var dialog = new DistributionForm(_weekStart);
        if (await dialog.InitializeAsync() && dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await ReloadAsync();
    }

    private async Task AvailabilityAsync()
    {
        using var dialog = new AvailabilityForm();
        await dialog.ReloadAsync();
        dialog.ShowDialog(FindForm());
        await ReloadAsync();
    }

    private record AssignmentRow(int Id, string Date, string Day, string Task, string Person, string Points, string State, string Source, int UserId);
}
