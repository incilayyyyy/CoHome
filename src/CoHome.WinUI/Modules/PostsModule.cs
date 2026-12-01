using CoHome.Business.Models;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.WinUI.Common;
using CoHome.WinUI.Forms;

namespace CoHome.WinUI.Modules;

/// <summary>Duyuru, arıza ve şikayetler. Şikayetler için yapay zeka arabulucuya sorulabilir.</summary>
public class PostsModule : ModuleBase
{
    private readonly DataGridView _grid = Ui.Grid();
    private readonly ComboBox _filter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly CheckBox _includeResolved = new() { Text = "Çözülenleri de göster", AutoSize = true, Checked = true, Margin = new Padding(8, 7, 3, 3) };
    private readonly TextBox _body = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.White, BorderStyle = BorderStyle.None };
    private readonly Button _mediateButton;

    public override string Title => "Duyuru, arıza ve şikayetler";

    public PostsModule()
    {
        Ui.AddColumn(_grid, "Tarih", nameof(PostRow.Date), 70);
        Ui.AddColumn(_grid, "Tür", nameof(PostRow.Type), 50);
        Ui.AddColumn(_grid, "Başlık", nameof(PostRow.Title), 180);
        Ui.AddColumn(_grid, "Yazan", nameof(PostRow.Author), 90);
        Ui.AddColumn(_grid, "Öncelik / ilgili", nameof(PostRow.Extra), 80);
        Ui.AddColumn(_grid, "Durum", nameof(PostRow.Status), 70);
        _grid.SelectionChanged += (_, _) => ShowSelected();

        _mediateButton = Ui.Button("Arabulucuya sor (yapay zeka)", async (_, _) => await MediateAsync(), primary: true);
        _mediateButton.Enabled = false;

        var layout = new TableLayoutPanel { ColumnCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(Ui.Card("Gönderiler", _grid), 0, 0);
        var detail = new Panel();
        var detailBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
        detailBar.Controls.Add(_mediateButton);
        _body.Dock = DockStyle.Fill;
        detail.Controls.Add(_body);
        detail.Controls.Add(detailBar);
        layout.Controls.Add(Ui.Card("Ayrıntı", detail), 1, 0);

        var toolbar = BuildLayout(layout);
        toolbar.Controls.Add(Ui.Button("Yeni duyuru", async (_, _) => await NewPostAsync(PostKind.Announcement), primary: true));
        toolbar.Controls.Add(Ui.Button("Arıza bildir", async (_, _) => await NewPostAsync(PostKind.Maintenance)));
        toolbar.Controls.Add(Ui.Button("Şikayet yaz", async (_, _) => await NewPostAsync(PostKind.Complaint)));
        toolbar.Controls.Add(Ui.Button("İlgileniliyor", async (_, _) => await SetStatusAsync(PostStatus.InProgress)));
        toolbar.Controls.Add(Ui.Button("Çözüldü", async (_, _) => await SetStatusAsync(PostStatus.Resolved)));
        toolbar.Controls.Add(Ui.Button("Sil", async (_, _) => await DeleteAsync()));
        toolbar.Controls.Add(Ui.Text("Göster:"));
        toolbar.Controls.Add(_filter);
        toolbar.Controls.Add(_includeResolved);

        _filter.Items.AddRange(new object[] { "Tümü", "Duyuru", "Arıza", "Şikayet" });
        _filter.SelectedIndex = 0;
        _filter.SelectedIndexChanged += async (_, _) => await ReloadAsync();
        _includeResolved.CheckedChanged += async (_, _) => await ReloadAsync();
    }

    protected override async Task LoadDataAsync()
    {
        await using var scope = Services.CreateScope();
        var posts = await scope.Posts.GetAllPostsAsync(Me, _includeResolved.Checked);
        var names = (await scope.House.GetResidentsAsync(Me, includeInactive: true)).ToDictionary(u => u.Id, u => u.FullName);

        var filter = _filter.SelectedItem as string;
        Ui.Bind(_grid, posts
            .Where(p => filter is null or "Tümü" || p.DisplayType == filter)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PostRow(p.Id, Format.DateTime(p.CreatedAt), p.DisplayType, p.Title, p.AuthorUser?.FullName ?? "-",
                p switch
                {
                    MaintenanceRequest m => DisplayText.Of(m.Priority),
                    Complaint { TargetUserId: int target } => names.GetValueOrDefault(target, "-"),
                    _ => ""
                },
                DisplayText.Of(p.Status), p.Body, p is Complaint, p.AuthorUserId)));
        ShowSelected();
    }

    private void ShowSelected()
    {
        var row = Ui.Selected<PostRow>(_grid);
        _body.Text = row is null ? "" : $"{row.Title}\r\n{row.Type} · {row.Author} · {row.Date}\r\n\r\n{row.Body}";
        _mediateButton.Enabled = row is { IsComplaint: true } && row.Status != DisplayText.Of(PostStatus.Resolved);
    }

    private async Task NewPostAsync(PostKind kind)
    {
        using var dialog = new PostForm(kind);
        if (await dialog.InitializeAsync() && dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await ReloadAsync();
    }

    private async Task SetStatusAsync(PostStatus status)
    {
        if (Ui.Selected<PostRow>(_grid) is { } row)
            await ChangeAsync(s => s.Posts.UpdateStatusAsync(Me, row.Id, status));
    }

    private async Task DeleteAsync()
    {
        if (Ui.Selected<PostRow>(_grid) is { } row && Ui.Confirm(FindForm(), $"\"{row.Title}\" silinsin mi?"))
            await ChangeAsync(s => s.Posts.DeletePostAsync(Me, row.Id));
    }

    private async Task MediateAsync()
    {
        if (Ui.Selected<PostRow>(_grid) is not { IsComplaint: true } row)
            return;
        using var dialog = new MediationForm(row.Id, row.Title);
        dialog.ShowDialog(FindForm());
        await ReloadAsync();
    }

    private record PostRow(int Id, string Date, string Type, string Title, string Author, string Extra, string Status, string Body, bool IsComplaint, int AuthorId);
}
