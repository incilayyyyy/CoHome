using CoHome.Business.Models;
using CoHome.Entities;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Forms;

/// <summary>Bir giderin kalemleri ve kimin payına ne düştüğü (salt okunur).</summary>
public class ExpenseDetailForm : Form
{
    public ExpenseDetailForm(Expense expense)
    {
        Text = expense.Title;
        Font = Theme.Base;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(640, 520);
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Padding = new Padding(16);

        var info = new Label
        {
            Dock = DockStyle.Top, Height = 70,
            Text = $"{Format.Date(expense.Date)}  ·  {expense.Category?.Name}  ·  Ödeyen: {expense.PaidByUser?.FullName}\n" +
                   $"Tutar: {Format.Money(expense.TotalAmount)}  ·  Bölüşüm: {DisplayText.Of(expense.SplitMethod)}" +
                   (expense.ReceiptId.HasValue ? "  ·  Fişten oluşturuldu" : string.Empty)
        };

        var shares = Ui.Grid();
        Ui.AddColumn(shares, "Sakin", "Name", 150);
        Ui.AddMoneyColumn(shares, "Payı", "Amount");
        shares.DataSource = expense.Shares
            .OrderByDescending(s => s.ShareAmount)
            .Select(s => new { Name = s.User?.FullName ?? "-", Amount = Format.Money(s.ShareAmount) })
            .ToList();

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = expense.Items.Count > 0 ? 4 : 2, ColumnCount = 1 };
        layout.Controls.Add(Ui.Section("Paylar"));
        layout.Controls.Add(shares);
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        if (expense.Items.Count > 0)
        {
            var items = Ui.Grid();
            Ui.AddColumn(items, "Kalem", "Name", 150);
            Ui.AddColumn(items, "Adet", "Quantity", 40, DataGridViewContentAlignment.MiddleRight);
            Ui.AddMoneyColumn(items, "Tutar", "Amount");
            Ui.AddColumn(items, "Kimin", "Owner", 90);
            items.DataSource = expense.Items
                .Select(i => new
                {
                    i.Name,
                    Quantity = Format.Number(i.Quantity),
                    Amount = Format.Money(i.Amount),
                    Owner = i.IsShared ? "Ortak" : i.OwnerUser?.FullName ?? "Kişisel"
                })
                .ToList();
            layout.Controls.Add(Ui.Section("Kalemler"));
            layout.Controls.Add(items);
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        }

        Controls.Add(layout);
        Controls.Add(info);
    }
}
