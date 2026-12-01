using CoHome.Entities;

namespace CoHome.WinUI.Forms;

/// <summary>Ev arkadaşına yapılan ödemenin kaydı. Alıcı onaylayınca bakiyeye yansır.</summary>
public class PaymentForm : DialogBase
{
    private readonly ComboBox _to;
    private readonly NumericUpDown _amount;
    private readonly DateTimePicker _date = NewDate(DateTime.Today);
    private readonly TextBox _note = NewTextBox();

    public PaymentForm(IEnumerable<User> recipients, int? toUserId, decimal amount) : base("Ödeme kaydet")
    {
        _to = AddField("Kime", NewCombo(recipients, u => u.FullName, u => u.Id, toUserId));
        _amount = AddField("Tutar (TL)", NewNumber(amount, 0, 1_000_000));
        _date.MaxDate = DateTime.Today;
        AddField("Tarih", _date);
        AddField("Not", _note);
    }

    protected override async Task SaveAsync()
    {
        await using var scope = Services.CreateScope();
        await scope.Payments.CreatePaymentAsync(Me, ValueOf<int>(_to), _amount.Value,
            string.IsNullOrWhiteSpace(_note.Text) ? null : _note.Text, _date.Value.Date);
    }
}
