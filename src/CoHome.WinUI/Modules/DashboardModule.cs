using CoHome.Business.Models;
using CoHome.WinUI.Common;
using CoHome.WinUI.Controls;

namespace CoHome.WinUI.Modules;

/// <summary>Ana sayfa: özet kutucukları, grafikler ve "bugün ne yapmalıyım" listeleri.</summary>
public class DashboardModule : ModuleBase
{
    private readonly Label _greeting = new() { AutoSize = true, Font = Theme.Base, ForeColor = Theme.TextMuted, Dock = DockStyle.Top, Padding = new Padding(2, 0, 0, 14) };

    private readonly StatTile _balanceTile = new("Bakiyem", Icons.Card, Theme.Accent(0));
    private readonly StatTile _spentTile = new("Bu ay ev harcaması", Icons.Bank, Theme.Accent(4));
    private readonly StatTile _scoreTile = new("Uyum skorum", Icons.Star, Theme.Accent(2));
    private readonly StatTile _tasksTile = new("Görevlerim", Icons.Tasks, Theme.Accent(1));
    private readonly StatTile _pendingTile = new("Bekleyenler", Icons.Clock, Theme.Accent(3));
    private readonly StatTile _stockTile = new("Azalan stok", Icons.Package, Theme.Accent(5));

    private readonly ColumnChart _spendingChart = new() { EmptyText = "Son 6 ayda harcama yok." };
    private readonly DonutChart _categoryChart = new() { EmptyText = "Son 6 ayda harcama yok.", CenterCaption = "6 ay" };
    private readonly ScoreBarChart _scoreChart = new() { EmptyText = "Henüz skor hesaplanmadı.\nRapor ekranından bir ayın raporunu oluşturun." };

    private readonly DataGridView _tasks = Ui.Grid();
    private readonly DataGridView _transfers = Ui.Grid();
    private readonly DataGridView _posts = Ui.Grid();

    public override string Title => "Ana sayfa";

    public DashboardModule()
    {
        // Küçük ekranlarda sayfa kaydırılabilsin
        AutoScroll = true;
        AutoScrollMinSize = new Size(900, 820);

        Ui.AddColumn(_tasks, "Son tarih", nameof(TaskRow.Due), 70);
        Ui.AddColumn(_tasks, "Görev", nameof(TaskRow.Name), 130);
        Ui.AddColumn(_tasks, "Durum", nameof(TaskRow.State), 70);

        Ui.AddColumn(_transfers, "Kim", nameof(TransferRow.From), 100);
        Ui.AddColumn(_transfers, "Kime", nameof(TransferRow.To), 100);
        Ui.AddMoneyColumn(_transfers, "Tutar", nameof(TransferRow.Amount));

        Ui.AddColumn(_posts, "Tür", nameof(PostRow.Type), 55);
        Ui.AddColumn(_posts, "Başlık", nameof(PostRow.Title), 160);
        Ui.AddColumn(_posts, "Durum", nameof(PostRow.Status), 70);

        // 1. satır: özet kutucukları
        var tiles = new TableLayoutPanel { Dock = DockStyle.Top, Height = 118, ColumnCount = 6, RowCount = 1, Padding = new Padding(0, 0, 0, 14) };
        foreach (var tile in new[] { _balanceTile, _spentTile, _scoreTile, _tasksTile, _pendingTile, _stockTile })
        {
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 6));
            tiles.Controls.Add(tile);
        }
        tiles.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _stockTile.Margin = new Padding(0);
        _stockTile.Cursor = _pendingTile.Cursor = _tasksTile.Cursor = Cursors.Hand;
        _stockTile.Click += (_, _) => Navigate?.Invoke(ModuleKeys.Inventory);
        _tasksTile.Click += (_, _) => Navigate?.Invoke(ModuleKeys.Tasks);
        _pendingTile.Click += (_, _) => Navigate?.Invoke(ModuleKeys.Balances);

        // 2. satır: grafikler
        var charts = Row(new[] { 40F, 32F, 28F }, 290);
        charts.Controls.Add(Ui.Card("Aylık ev harcaması", _spendingChart, "Son 6 ay, bu ay koyu renkte"), 0, 0);
        charts.Controls.Add(Ui.Card("Harcamalar nereye gitti?", _categoryChart, "Son 6 ayın kategorileri"), 1, 0);
        var scoreCard = Ui.Card("Ev uyum skorları", _scoreChart, "Son hesaplanan ay · ödeme 40 + görev 40 + stok 20");
        scoreCard.Margin = new Padding(0, 0, 0, 14);
        charts.Controls.Add(scoreCard, 2, 0);

        // 3. satır: listeler
        var tasksPanel = WithButtons(_tasks,
            Ui.Button("Seçili görevi tamamladım", async (_, _) => await CompleteSelectedAsync(), primary: true),
            Ui.Button("Tüm görevler", (_, _) => Navigate?.Invoke(ModuleKeys.Tasks)));
        var transfersPanel = WithButtons(_transfers, Ui.Button("Bakiyelere git", (_, _) => Navigate?.Invoke(ModuleKeys.Balances)));
        var postsPanel = WithButtons(_posts, Ui.Button("Duyurulara git", (_, _) => Navigate?.Invoke(ModuleKeys.Posts)));

        var lists = Row(new[] { 40F, 30F, 30F }, 0);
        lists.Dock = DockStyle.Fill;
        lists.MinimumSize = new Size(0, 280);
        lists.Controls.Add(Ui.Card("Önümüzdeki 7 günün görevlerim", tasksPanel), 0, 0);
        lists.Controls.Add(Ui.Card("Benimle ilgili ödemeler", transfersPanel), 1, 0);
        var postsCard = Ui.Card("Son duyuru, arıza ve şikayetler", postsPanel);
        postsCard.Margin = new Padding(0, 0, 0, 14);
        lists.Controls.Add(postsCard, 2, 0);

        var body = new Panel();
        body.Controls.Add(lists);
        body.Controls.Add(charts);
        body.Controls.Add(tiles);
        body.Controls.Add(_greeting);
        BuildLayout(body);
    }

    protected override async Task LoadDataAsync()
    {
        await using var scope = Services.CreateScope();
        var s = await scope.Dashboard.GetSummaryAsync(Me);

        _greeting.Text = $"Merhaba {s.UserFullName.Split(' ')[0]}, bugün {Format.Date(DateTime.Today)}, {Format.DayName(DateTime.Today)}.";

        _balanceTile.SetValue(Format.Balance(s.MyBalance),
            s.MyBalance > 0 ? "Ev arkadaşların sana borçlu" : s.MyBalance < 0 ? "Ev arkadaşlarına borcun var" : "Hesabın kapalı",
            Format.BalanceColor(s.MyBalance));
        _spentTile.SetValue(Format.Money(s.HouseSpentThisMonth), $"Senin payın: {Format.Money(s.MySpentShareThisMonth)}");
        _scoreTile.SetValue(s.MyLastScore is decimal score ? $"{Format.Number(score)} / 100" : "-",
            s.LastScorePeriod ?? "Henüz hesaplanmadı",
            s.MyLastScore is decimal sc ? ScoreBarChart.ColorForScore(sc) : null);
        _tasksTile.SetValue(s.MyUpcomingTasks.Count.ToString(),
            s.MyOverdueTaskCount > 0 ? $"{s.MyOverdueTaskCount} görevin gecikti" : "Önümüzdeki 7 gün, gecikme yok",
            s.MyOverdueTaskCount > 0 ? Theme.Negative : null);
        _pendingTile.SetValue((s.PaymentsAwaitingMyConfirmation + s.PendingReceiptCount).ToString(),
            $"{s.PaymentsAwaitingMyConfirmation} ödeme onayı, {s.PendingReceiptCount} fiş");
        _stockTile.SetValue(s.LowStockItems.Count.ToString(),
            s.LowStockItems.Count > 0 ? string.Join(", ", s.LowStockItems) : $"Listede {s.OpenShoppingItemCount} ürün var",
            s.LowStockItems.Count > 0 ? Theme.Warning : null);

        _spendingChart.SetItems(s.MonthlySpending.Select(m => new ChartItem(m.Label, m.Amount)));
        _categoryChart.SetItems(s.CategorySpending.Select(c => new ChartItem(c.Category, c.Amount)));
        _scoreChart.SetItems(s.LatestHouseScores.Select(r => new ChartItem(r.FullName, r.Score)));

        Ui.Bind(_tasks, s.MyUpcomingTasks.Select(t => new TaskRow(t.AssignmentId, Format.Date(t.DueDate), t.TaskName,
            t.IsOverdue ? "Gecikti" : t.DueDate.Date == DateTime.Today ? "Bugün" : Format.DayName(t.DueDate))));
        foreach (DataGridViewRow row in _tasks.Rows)
            if (row.DataBoundItem is TaskRow { State: "Gecikti" })
                row.DefaultCellStyle.ForeColor = Theme.Negative;

        Ui.Bind(_transfers, s.MyTransfers.Select(t => new TransferRow(t.FromName, t.ToName, Format.Money(t.Amount))));
        Ui.Bind(_posts, s.RecentPosts.Select(p => new PostRow(p.Type, p.Title, p.Status)));
    }

    private async Task CompleteSelectedAsync()
    {
        if (Ui.Selected<TaskRow>(_tasks) is not { } task)
            return;
        await ChangeAsync(scope => scope.Tasks.CompleteAsync(Me, task.Id));
    }

    private static TableLayoutPanel Row(float[] widths, int height)
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Top, Height = height, ColumnCount = widths.Length, RowCount = 1 };
        foreach (var width in widths)
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        return row;
    }

    private static Panel WithButtons(DataGridView grid, params Button[] buttons)
    {
        var panel = new Panel { BackColor = Theme.Card };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, BackColor = Theme.Card, Padding = new Padding(0, 8, 0, 0) };
        bar.Controls.AddRange(buttons);
        grid.Dock = DockStyle.Fill;
        panel.Controls.Add(grid);
        panel.Controls.Add(bar);
        return panel;
    }

    private record TaskRow(int Id, string Due, string Name, string State);
    private record TransferRow(string From, string To, string Amount);
    private record PostRow(string Type, string Title, string Status);
}
