using CoHome.Business.Models;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Modules;

/// <summary>Ana sayfa: özet kartları ve "bugün ne yapmalıyım" listeleri.</summary>
public class DashboardModule : ModuleBase
{
    private readonly Label _greeting = new() { AutoSize = true, Font = Theme.Section, ForeColor = Theme.TextMuted, Dock = DockStyle.Top, Padding = new Padding(0, 0, 0, 8) };
    private readonly FlowLayoutPanel _cards = new() { Dock = DockStyle.Top, Height = 120, WrapContents = false, AutoScroll = true };
    private readonly DataGridView _tasks = Ui.Grid();
    private readonly DataGridView _transfers = Ui.Grid();
    private readonly DataGridView _posts = Ui.Grid();
    private readonly ListBox _lowStock = new() { BorderStyle = BorderStyle.None, IntegralHeight = false };

    public override string Title => "Ana sayfa";

    public DashboardModule()
    {
        Ui.AddColumn(_tasks, "Son tarih", nameof(TaskRow.Due), 70);
        Ui.AddColumn(_tasks, "Görev", nameof(TaskRow.Name), 130);
        Ui.AddColumn(_tasks, "Durum", nameof(TaskRow.State), 70);

        Ui.AddColumn(_transfers, "Kim", nameof(TransferRow.From), 100);
        Ui.AddColumn(_transfers, "Kime", nameof(TransferRow.To), 100);
        Ui.AddMoneyColumn(_transfers, "Tutar", nameof(TransferRow.Amount));

        Ui.AddColumn(_posts, "Tür", nameof(PostRow.Type), 55);
        Ui.AddColumn(_posts, "Başlık", nameof(PostRow.Title), 160);
        Ui.AddColumn(_posts, "Durum", nameof(PostRow.Status), 70);

        var completeButton = Ui.Button("Seçili görevi tamamladım", async (_, _) => await CompleteSelectedAsync(), primary: true);
        var tasksPanel = new Panel();
        var tasksBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
        tasksBar.Controls.Add(completeButton);
        tasksBar.Controls.Add(Ui.Button("Tüm görevler", (_, _) => Navigate?.Invoke(ModuleKeys.Tasks)));
        _tasks.Dock = DockStyle.Fill;
        tasksPanel.Controls.Add(_tasks);
        tasksPanel.Controls.Add(tasksBar);

        var transfersPanel = new Panel();
        var transfersBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
        transfersBar.Controls.Add(Ui.Button("Bakiyelere git", (_, _) => Navigate?.Invoke(ModuleKeys.Balances)));
        _transfers.Dock = DockStyle.Fill;
        transfersPanel.Controls.Add(_transfers);
        transfersPanel.Controls.Add(transfersBar);

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        grid.Controls.Add(Ui.Card("Önümüzdeki 7 günün görevlerim", tasksPanel), 0, 0);
        grid.Controls.Add(Ui.Card("Benimle ilgili ödemeler", transfersPanel), 1, 0);
        grid.Controls.Add(Ui.Card("Son duyuru, arıza ve şikayetler", _posts), 0, 1);
        grid.Controls.Add(Ui.Card("Azalan stok", _lowStock), 1, 1);

        var body = new Panel();
        body.Controls.Add(grid);
        body.Controls.Add(_cards);
        body.Controls.Add(_greeting);
        BuildLayout(body);
    }

    protected override async Task LoadDataAsync()
    {
        await using var scope = Services.CreateScope();
        var s = await scope.Dashboard.GetSummaryAsync(Me);

        _greeting.Text = $"Merhaba {s.UserFullName.Split(' ')[0]}, {Format.Date(DateTime.Today)} {Format.DayName(DateTime.Today)}";

        _cards.Controls.Clear();
        _cards.Controls.Add(StatCard("Bakiyem", Format.Balance(s.MyBalance),
            s.MyBalance > 0 ? "Ev arkadaşların sana borçlu" : s.MyBalance < 0 ? "Ev arkadaşlarına borcun var" : "Hesabın kapalı",
            Format.BalanceColor(s.MyBalance)));
        _cards.Controls.Add(StatCard("Bu ay ev harcaması", Format.Money(s.HouseSpentThisMonth), $"Senin payın: {Format.Money(s.MySpentShareThisMonth)}"));
        _cards.Controls.Add(StatCard("Uyum skorum", s.MyLastScore is decimal score ? $"{Format.Number(score)} / 100" : "-",
            s.LastScorePeriod ?? "Henüz hesaplanmadı"));
        _cards.Controls.Add(StatCard("Görevlerim", s.MyUpcomingTasks.Count.ToString(),
            s.MyOverdueTaskCount > 0 ? $"{s.MyOverdueTaskCount} görevin gecikti" : "Geciken görevin yok",
            s.MyOverdueTaskCount > 0 ? Theme.Negative : null));
        _cards.Controls.Add(StatCard("Bekleyenler", (s.PaymentsAwaitingMyConfirmation + s.PendingReceiptCount).ToString(),
            $"{s.PaymentsAwaitingMyConfirmation} ödeme onayı, {s.PendingReceiptCount} fiş"));

        Ui.Bind(_tasks, s.MyUpcomingTasks.Select(t => new TaskRow(t.AssignmentId, Format.Date(t.DueDate), t.TaskName,
            t.IsOverdue ? "Gecikti" : t.DueDate.Date == DateTime.Today ? "Bugün" : Format.DayName(t.DueDate))));
        foreach (DataGridViewRow row in _tasks.Rows)
            if (row.DataBoundItem is TaskRow { State: "Gecikti" })
                row.DefaultCellStyle.ForeColor = Theme.Negative;

        Ui.Bind(_transfers, s.MyTransfers.Select(t => new TransferRow(t.FromName, t.ToName, Format.Money(t.Amount))));
        Ui.Bind(_posts, s.RecentPosts.Select(p => new PostRow(p.Type, p.Title, p.Status)));

        _lowStock.Items.Clear();
        if (s.LowStockItems.Count == 0)
            _lowStock.Items.Add("Azalan ürün yok.");
        foreach (var item in s.LowStockItems)
            _lowStock.Items.Add("• " + item);
        _lowStock.Items.Add($"Alışveriş listesinde {s.OpenShoppingItemCount} ürün var.");
    }

    private async Task CompleteSelectedAsync()
    {
        if (Ui.Selected<TaskRow>(_tasks) is not { } task)
            return;
        await ChangeAsync(scope => scope.Tasks.CompleteAsync(Me, task.Id));
    }

    private static Panel StatCard(string title, string value, string note, Color? valueColor = null)
    {
        var card = new Panel { Width = 210, Height = 100, BackColor = Theme.Card, Margin = new Padding(0, 0, 12, 8), Padding = new Padding(14, 10, 10, 8) };
        card.Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, card.ClientRectangle, Theme.Border, ButtonBorderStyle.Solid);
        card.Controls.Add(new Label { Text = note, Dock = DockStyle.Top, Height = 22, Font = Theme.Small, ForeColor = Theme.TextMuted });
        card.Controls.Add(new Label { Text = value, Dock = DockStyle.Top, Height = 40, Font = Theme.Big, ForeColor = valueColor ?? Color.Black });
        card.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 22, ForeColor = Theme.TextMuted });
        return card;
    }

    private record TaskRow(int Id, string Due, string Name, string State);
    private record TransferRow(string From, string To, string Amount);
    private record PostRow(string Type, string Title, string Status);
}
