using CoHome.Entities;
using CoHome.WinUI.Common;
using CoHome.WinUI.Forms;

namespace CoHome.WinUI.Modules;

/// <summary>Bakiyeler: net bakiyeler, borç sadeleştirme önerisi ve transfer geçmişi (onay / iptal).</summary>
public class BalancesModule : ModuleBase
{
    private readonly DataGridView _balances = Ui.Grid();
    private readonly DataGridView _transfers = Ui.Grid();
    private readonly DataGridView _payments = Ui.Grid();
    private readonly Label _simplifyNote = new() { Dock = DockStyle.Bottom, Height = 40, ForeColor = Theme.TextMuted, Font = Theme.Small };
    private List<User> _residents = new();

    public override string Title => "Bakiyeler ve ödemeler";

    public BalancesModule()
    {
        Ui.AddColumn(_balances, "Sakin", nameof(BalanceRow.Name), 140);
        Ui.AddMoneyColumn(_balances, "Net bakiye", nameof(BalanceRow.Amount));
        Ui.AddColumn(_balances, "Durum", nameof(BalanceRow.State), 100);

        Ui.AddColumn(_transfers, "Ödeyecek", nameof(TransferRow.From), 110);
        Ui.AddColumn(_transfers, "Alacak", nameof(TransferRow.To), 110);
        Ui.AddMoneyColumn(_transfers, "Tutar", nameof(TransferRow.Amount));

        Ui.AddColumn(_payments, "Tarih", nameof(PaymentRow.Date), 60);
        Ui.AddColumn(_payments, "Gönderen", nameof(PaymentRow.From), 100);
        Ui.AddColumn(_payments, "Alan", nameof(PaymentRow.To), 100);
        Ui.AddMoneyColumn(_payments, "Tutar", nameof(PaymentRow.Amount), 70);
        Ui.AddColumn(_payments, "Not", nameof(PaymentRow.Note), 120);
        Ui.AddColumn(_payments, "Durum", nameof(PaymentRow.State), 80);

        _simplifyNote.Text = "Borç sadeleştirme: herkes yalnızca bu ödemeleri yaparsa tüm hesaplar kapanır (en fazla kişi sayısı − 1 ödeme).";

        var transfersPanel = new Panel();
        var transfersBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
        transfersBar.Controls.Add(Ui.Button("Seçili ödemeyi yaptım", async (_, _) => await PaySuggestedAsync(), primary: true));
        transfersPanel.Controls.Add(_transfers);
        transfersPanel.Controls.Add(_simplifyNote);
        transfersPanel.Controls.Add(transfersBar);
        _transfers.Dock = DockStyle.Fill;

        var paymentsPanel = new Panel();
        var paymentsBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
        paymentsBar.Controls.Add(Ui.Button("Yeni ödeme", async (_, _) => await NewPaymentAsync(null, 0), primary: true));
        paymentsBar.Controls.Add(Ui.Button("Onayla (bana gelen)", async (_, _) => await ConfirmAsync()));
        paymentsBar.Controls.Add(Ui.Button("İptal et (benim gönderdiğim)", async (_, _) => await CancelAsync()));
        paymentsPanel.Controls.Add(_payments);
        paymentsPanel.Controls.Add(paymentsBar);
        _payments.Dock = DockStyle.Fill;

        var layout = new TableLayoutPanel { ColumnCount = 2, RowCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        layout.Controls.Add(Ui.Card("Net bakiyeler", _balances), 0, 0);
        layout.Controls.Add(Ui.Card("Önerilen ödemeler", transfersPanel), 1, 0);
        var history = Ui.Card("Ödeme geçmişi", paymentsPanel);
        layout.Controls.Add(history, 0, 1);
        layout.SetColumnSpan(history, 2);

        BuildLayout(layout);
    }

    protected override async Task LoadDataAsync()
    {
        await using var scope = Services.CreateScope();
        _residents = await scope.House.GetResidentsAsync(Me, includeInactive: true);
        var names = _residents.ToDictionary(r => r.Id, r => r.FullName);
        string NameOf(int id) => names.TryGetValue(id, out var n) ? n : $"#{id}";

        var balances = await scope.Balances.GetBalancesAsync(Me);
        Ui.Bind(_balances, balances.OrderByDescending(b => b.Value).Select(b => new BalanceRow(NameOf(b.Key), Format.Balance(b.Value),
            b.Value > 0 ? "Alacaklı" : b.Value < 0 ? "Borçlu" : "Hesap kapalı", b.Value)));
        foreach (DataGridViewRow row in _balances.Rows)
            row.Cells[1].Style.ForeColor = Format.BalanceColor(((BalanceRow)row.DataBoundItem!).Value);

        var transfers = await scope.Balances.GetSimplifiedTransfersAsync(Me);
        Ui.Bind(_transfers, transfers.Select(t => new TransferRow(t.FromUserId, NameOf(t.FromUserId), t.ToUserId, NameOf(t.ToUserId), Format.Money(t.Amount), t.Amount)));

        var payments = await scope.Payments.GetPaymentsAsync(Me);
        Ui.Bind(_payments, payments.Select(p => new PaymentRow(p.Id, Format.Date(p.Date), p.FromUser?.FullName ?? NameOf(p.FromUserId),
            p.ToUser?.FullName ?? NameOf(p.ToUserId), Format.Money(p.Amount), p.Note ?? "", p.IsConfirmed ? "Onaylandı" : "Onay bekliyor",
            p.FromUserId, p.ToUserId, p.IsConfirmed)));
    }

    private async Task PaySuggestedAsync()
    {
        if (Ui.Selected<TransferRow>(_transfers) is not { } t)
            return;
        if (t.FromId != Session.UserId)
        {
            Ui.Warn(FindForm(), "Bu ödemeyi yalnızca ödeyecek kişi kaydedebilir.");
            return;
        }
        await NewPaymentAsync(t.ToId, t.Value);
    }

    private async Task NewPaymentAsync(int? toUserId, decimal amount)
    {
        var others = _residents.Where(r => r.IsActive && r.Id != Session.UserId).ToList();
        using var dialog = new PaymentForm(others, toUserId, amount);
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Ui.Info(FindForm(), "Ödeme kaydedildi. Parayı alan kişi onaylayınca bakiyeler güncellenir.");
            await ReloadAsync();
        }
    }

    private async Task ConfirmAsync()
    {
        if (Ui.Selected<PaymentRow>(_payments) is not { } p)
            return;
        await ChangeAsync(s => s.Payments.ConfirmPaymentAsync(Me, p.Id));
    }

    private async Task CancelAsync()
    {
        if (Ui.Selected<PaymentRow>(_payments) is not { } p || !Ui.Confirm(FindForm(), "Bu ödeme kaydı iptal edilsin mi?"))
            return;
        await ChangeAsync(s => s.Payments.CancelPaymentAsync(Me, p.Id));
    }

    private record BalanceRow(string Name, string Amount, string State, decimal Value);
    private record TransferRow(int FromId, string From, int ToId, string To, string Amount, decimal Value);
    private record PaymentRow(int Id, string Date, string From, string To, string Amount, string Note, string State, int FromId, int ToId, bool Confirmed);
}
