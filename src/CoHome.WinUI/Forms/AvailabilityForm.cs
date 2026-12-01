using CoHome.Entities.Enums;
using CoHome.WinUI.Common;
using CoHome.WinUI.Modules;

namespace CoHome.WinUI.Forms;

/// <summary>Müsaitlik: sınav haftası, seyahat gibi dönemler. Akıllı dağıtım bu günlerde görev vermez.</summary>
public class AvailabilityForm : Form
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly DateTimePicker _start = new() { Format = DateTimePickerFormat.Short, Width = 120 };
    private readonly DateTimePicker _end = new() { Format = DateTimePickerFormat.Short, Width = 120 };
    private readonly ComboBox _type = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly TextBox _note = new() { Width = 200 };

    public AvailabilityForm()
    {
        Text = "Müsaitlik";
        Font = Theme.Base;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(860, 480);
        ShowInTaskbar = false;
        BackColor = Color.White;
        Padding = new Padding(16);

        Ui.AddColumn(_grid, "Sakin", "Person", 110);
        Ui.AddColumn(_grid, "Başlangıç", "Start", 60);
        Ui.AddColumn(_grid, "Bitiş", "End", 60);
        Ui.AddColumn(_grid, "Tür", "Type", 70);
        Ui.AddColumn(_grid, "Not", "Note", 140);

        foreach (var type in new[] { AvailabilityType.ExamWeek, AvailabilityType.Away, AvailabilityType.Busy })
            _type.Items.Add(new ComboItem(TasksModule.TypeText(type), type));
        _type.SelectedIndex = 0;
        _start.Value = DateTime.Today;
        _end.Value = DateTime.Today.AddDays(6);

        var add = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        add.Controls.Add(Ui.Text("Başlangıç"));
        add.Controls.Add(_start);
        add.Controls.Add(Ui.Text("Bitiş"));
        add.Controls.Add(_end);
        add.Controls.Add(_type);
        add.Controls.Add(Ui.Text("Not"));
        add.Controls.Add(_note);
        add.Controls.Add(Ui.Button("Ekle", async (_, _) => await AddAsync(), primary: true));

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        bottom.Controls.Add(Ui.Button("Kapat", (_, _) => Close()));
        bottom.Controls.Add(Ui.Button("Seçili kaydı sil", async (_, _) => await DeleteAsync()));

        Controls.Add(_grid);
        Controls.Add(bottom);
        Controls.Add(add);
        Controls.Add(new Label { Dock = DockStyle.Top, Height = 28, ForeColor = Theme.TextMuted, Text = "Kendi müsaitliğinizi ekleyin; evdeki herkesin önümüzdeki 60 günlük kayıtları aşağıda." });
    }

    private static int Me => AppHost.Session.RequireUserId();

    public async Task ReloadAsync()
    {
        try
        {
            await using var scope = AppHost.Services.CreateScope();
            var list = await scope.Tasks.GetAvailabilitiesAsync(Me, DateTime.Today.AddDays(-7), DateTime.Today.AddDays(60));
            _grid.DataSource = list.OrderBy(a => a.StartDate).Select(a => new AvailabilityRow(a.Id, a.User?.FullName ?? "-",
                Format.Date(a.StartDate), Format.Date(a.EndDate), TasksModule.TypeText(a.Type), a.Note ?? "")).ToList();
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(this, ex);
        }
    }

    private async Task AddAsync()
    {
        try
        {
            await using var scope = AppHost.Services.CreateScope();
            await scope.Tasks.AddAvailabilityAsync(Me, _start.Value.Date, _end.Value.Date, (AvailabilityType)((ComboItem)_type.SelectedItem!).Value,
                string.IsNullOrWhiteSpace(_note.Text) ? null : _note.Text);
            _note.Clear();
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(this, ex);
        }
        await ReloadAsync();
    }

    private async Task DeleteAsync()
    {
        if (Ui.Selected<AvailabilityRow>(_grid) is not { } row)
            return;
        try
        {
            await using var scope = AppHost.Services.CreateScope();
            await scope.Tasks.DeleteAvailabilityAsync(Me, row.Id);
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(this, ex);
        }
        await ReloadAsync();
    }

    private record AvailabilityRow(int Id, string Person, string Start, string End, string Type, string Note);
}
