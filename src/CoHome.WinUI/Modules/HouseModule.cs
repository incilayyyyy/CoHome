using CoHome.AI.Core;
using CoHome.Business.Models;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.WinUI.Common;
using CoHome.WinUI.Forms;

namespace CoHome.WinUI.Modules;

/// <summary>
/// Ev ayarları: ev bilgileri ve davet kodu, sakinler, odalar, gider kategorileri, görev tanımları ve hesabım.
/// Herkes görür; değişiklikleri yalnızca ev yöneticisi yapabilir (servisler de ayrıca kontrol eder).
/// </summary>
public class HouseModule : ModuleBase
{
    private readonly Label _houseInfo = new() { AutoSize = true, Font = Theme.Base, Margin = new Padding(3, 6, 3, 12) };
    private readonly Label _inviteCode = new() { AutoSize = true, Font = new Font("Consolas", 20F, FontStyle.Bold), ForeColor = Theme.Primary, Margin = new Padding(3, 4, 3, 8) };
    private readonly DataGridView _residents = Ui.Grid();
    private readonly DataGridView _rooms = Ui.Grid();
    private readonly DataGridView _categories = Ui.Grid();
    private readonly DataGridView _templates = Ui.Grid();
    private readonly Label _aiResult = new() { AutoSize = true, MaximumSize = new Size(640, 0), Margin = new Padding(3, 8, 3, 3) };
    private House? _house;
    private List<Room> _roomList = new();

    public override string Title => "Ev ayarları";

    public HouseModule()
    {
        var admin = Session.IsAdmin;
        var tabs = new TabControl { Padding = new Point(14, 5) };
        tabs.TabPages.Add(BuildHousePage(admin));
        tabs.TabPages.Add(BuildResidentsPage(admin));
        tabs.TabPages.Add(BuildRoomsPage(admin));
        tabs.TabPages.Add(BuildCategoriesPage(admin));
        tabs.TabPages.Add(BuildTemplatesPage(admin));
        tabs.TabPages.Add(BuildAccountPage());
        BuildLayout(tabs);
    }

    // ---------- Sekmeler ----------

    private TabPage BuildHousePage(bool admin)
    {
        var flow = Page();
        flow.Controls.Add(Ui.Section("Ev bilgileri"));
        flow.Controls.Add(_houseInfo);
        flow.Controls.Add(Ui.Section("Davet kodu"));
        flow.Controls.Add(Ui.Text("Yeni ev arkadaşınız kayıt olurken bu kodu girerek eve katılır.", muted: true));
        flow.Controls.Add(_inviteCode);
        var bar = new FlowLayoutPanel { AutoSize = true };
        bar.Controls.Add(Ui.Button("Kodu kopyala", (_, _) => { if (_house is not null) { Clipboard.SetText(_house.InviteCode); Ui.Info(FindForm(), "Davet kodu kopyalandı."); } }));
        if (admin)
        {
            bar.Controls.Add(Ui.Button("Yeni kod üret", async (_, _) => await RegenerateCodeAsync()));
            bar.Controls.Add(Ui.Button("Ev bilgilerini düzenle", async (_, _) => await EditHouseAsync(), primary: true));
        }
        flow.Controls.Add(bar);
        return Wrap("Ev", flow);
    }

    private TabPage BuildResidentsPage(bool admin)
    {
        Ui.AddColumn(_residents, "Ad soyad", nameof(ResidentRow.Name), 130);
        Ui.AddColumn(_residents, "E-posta", nameof(ResidentRow.Email), 140);
        Ui.AddColumn(_residents, "Rol", nameof(ResidentRow.Role), 80);
        Ui.AddColumn(_residents, "Oda", nameof(ResidentRow.Room), 80);
        Ui.AddColumn(_residents, "Durum", nameof(ResidentRow.State), 50);
        var bar = Ui.Toolbar();
        if (admin)
        {
            bar.Controls.Add(Ui.Button("Odaya yerleştir", async (_, _) => await AssignRoomAsync(), primary: true));
            bar.Controls.Add(Ui.Button("Yönetici yap / sakin yap", async (_, _) => await ToggleRoleAsync()));
            bar.Controls.Add(Ui.Button("Pasife al / aktif et", async (_, _) => await ToggleActiveAsync()));
        }
        return GridPage("Sakinler", _residents, bar);
    }

    private TabPage BuildRoomsPage(bool admin)
    {
        Ui.AddColumn(_rooms, "Oda", nameof(RoomRow.Name), 120);
        Ui.AddColumn(_rooms, "Kapasite", nameof(RoomRow.Capacity), 50, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_rooms, "Kalanlar", nameof(RoomRow.People), 200);
        var bar = Ui.Toolbar();
        if (admin)
        {
            bar.Controls.Add(Ui.Button("Oda ekle", async (_, _) => await EditRoomAsync(null), primary: true));
            bar.Controls.Add(Ui.Button("Düzenle", async (_, _) => await EditRoomAsync(Ui.Selected<RoomRow>(_rooms))));
            bar.Controls.Add(Ui.Button("Sil", async (_, _) => await DeleteRoomAsync()));
        }
        return GridPage("Odalar", _rooms, bar);
    }

    private TabPage BuildCategoriesPage(bool admin)
    {
        Ui.AddColumn(_categories, "Kategori", nameof(CategoryRow.Name), 150);
        Ui.AddColumn(_categories, "Varsayılan", nameof(CategoryRow.Shared), 100);
        var bar = Ui.Toolbar();
        if (admin)
        {
            bar.Controls.Add(Ui.Button("Kategori ekle", async (_, _) => await AddCategoryAsync(), primary: true));
            bar.Controls.Add(Ui.Button("Sil", async (_, _) => await DeleteCategoryAsync()));
        }
        return GridPage("Gider kategorileri", _categories, bar);
    }

    private TabPage BuildTemplatesPage(bool admin)
    {
        Ui.AddColumn(_templates, "Görev", nameof(TemplateRow.Name), 130);
        Ui.AddColumn(_templates, "Zorluk (1-5)", nameof(TemplateRow.Difficulty), 50, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_templates, "Süre (dk)", nameof(TemplateRow.Minutes), 50, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_templates, "Tekrar (gün)", nameof(TemplateRow.Recurrence), 50, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_templates, "Puan", nameof(TemplateRow.Points), 40, DataGridViewContentAlignment.MiddleRight);
        Ui.AddColumn(_templates, "Açıklama", nameof(TemplateRow.Description), 160);
        var bar = Ui.Toolbar();
        if (admin)
        {
            bar.Controls.Add(Ui.Button("Görev ekle", async (_, _) => await EditTemplateAsync(null), primary: true));
            bar.Controls.Add(Ui.Button("Düzenle", async (_, _) => await EditTemplateAsync(Ui.Selected<TemplateRow>(_templates))));
            bar.Controls.Add(Ui.Button("Sil", async (_, _) => await DeleteTemplateAsync()));
        }
        bar.Controls.Add(Ui.Text("Puan = zorluk × süre / 15 dk. Akıllı dağıtım ve uyum skoru bu puanı kullanır.", muted: true));
        return GridPage("Görev tanımları", _templates, bar);
    }

    private TabPage BuildAccountPage()
    {
        var flow = Page();
        flow.Controls.Add(Ui.Section("Hesabım"));
        flow.Controls.Add(Ui.Text($"{Session.FullName}  ·  {Session.Email}  ·  {DisplayText.Of(Session.Role)}"));
        flow.Controls.Add(Ui.Button("Şifremi değiştir", (_, _) => { using var d = new ChangePasswordForm(); d.ShowDialog(FindForm()); }));
        flow.Controls.Add(Ui.Section("Yapay zeka"));
        flow.Controls.Add(Ui.Text(Services.IsDemoAi
            ? "Demo modu: API anahtarı bulunamadı, hazır örnek yanıtlar kullanılıyor. Anahtar appsettings.Local.json dosyasına yazılır (README)."
            : $"Sağlayıcı: {Services.AiClient.ProviderName}. Anahtar appsettings.Local.json dosyasından okunuyor.", muted: true));
        flow.Controls.Add(Ui.Button("Yapay zeka bağlantısını test et", async (_, _) => await TestAiAsync()));
        flow.Controls.Add(_aiResult);
        return Wrap("Hesabım", flow);
    }

    private static FlowLayoutPanel Page() => new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(8) };

    private static TabPage Wrap(string title, Control content)
    {
        var page = new TabPage(title) { BackColor = Color.White, Padding = new Padding(12) };
        page.Controls.Add(content);
        return page;
    }

    private static TabPage GridPage(string title, DataGridView grid, FlowLayoutPanel bar)
    {
        var page = new TabPage(title) { BackColor = Color.White, Padding = new Padding(12) };
        grid.Dock = DockStyle.Fill;
        page.Controls.Add(grid);
        page.Controls.Add(bar);
        return page;
    }

    // ---------- Veri ----------

    protected override async Task LoadDataAsync()
    {
        await using var scope = Services.CreateScope();
        _house = await scope.House.GetHouseAsync(Me);
        var residents = await scope.House.GetResidentsAsync(Me, includeInactive: true);
        _roomList = await scope.House.GetRoomsAsync(Me);
        var categories = await scope.Expenses.GetCategoriesAsync(Me);
        var templates = await scope.Tasks.GetTemplatesAsync(Me);

        _houseInfo.Text = $"{_house.Name}\n{_house.Address ?? "Adres girilmemiş"}\n{residents.Count(r => r.IsActive)} aktif sakin, {_roomList.Count} oda";
        _inviteCode.Text = _house.InviteCode;

        Ui.Bind(_residents, residents.OrderByDescending(r => r.IsActive).ThenBy(r => r.FullName).Select(r => new ResidentRow(r.Id, r.FullName, r.Email,
            DisplayText.Of(r.Role), r.Room?.Name ?? "-", r.IsActive ? "Aktif" : "Pasif", r.Role, r.IsActive, r.RoomId)));
        Ui.Bind(_rooms, _roomList.Select(r => new RoomRow(r.Id, r.Name, r.Capacity.ToString(), string.Join(", ", r.Users.Select(u => u.FullName)), r.Capacity)));
        Ui.Bind(_categories, categories.Select(c => new CategoryRow(c.Id, c.Name, c.DefaultShared ? "Ortak gider" : "Kişisel gider")));
        Ui.Bind(_templates, templates.Select(t => new TemplateRow(t.Id, t.Name, t.Difficulty.ToString(), t.EstimatedMinutes.ToString(),
            t.RecurrenceDays.ToString(), Format.Number(t.Points), t.Description ?? "", t.Difficulty, t.EstimatedMinutes, t.RecurrenceDays)));
    }

    // ---------- İşlemler ----------

    private async Task EditHouseAsync()
    {
        if (_house is null)
            return;
        using var dialog = new TextFieldsForm("Ev bilgileri", ("Ev adı", _house.Name), ("Adres", _house.Address ?? ""));
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await ChangeAsync(s => s.House.UpdateHouseAsync(Me, dialog.Values[0], dialog.Values[1]));
            if (FindForm() is MainForm main)
                main.SetHouseName(dialog.Values[0]);
        }
    }

    private async Task RegenerateCodeAsync()
    {
        if (Ui.Confirm(FindForm(), "Yeni davet kodu üretilsin mi? Eski kod artık çalışmaz."))
            await ChangeAsync(async s => await s.House.RegenerateInviteCodeAsync(Me));
    }

    private async Task AssignRoomAsync()
    {
        if (Ui.Selected<ResidentRow>(_residents) is not { } resident)
            return;
        var options = new List<(string Name, int Id)> { ("Odası yok", 0) };
        options.AddRange(_roomList.Select(r => (r.Name, r.Id)));
        using var dialog = new ChoiceForm($"{resident.Name} - oda", "Oda", options, resident.RoomId ?? 0);
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await ChangeAsync(s => s.House.AssignRoomAsync(Me, resident.Id, dialog.SelectedId == 0 ? null : dialog.SelectedId));
    }

    private async Task ToggleRoleAsync()
    {
        if (Ui.Selected<ResidentRow>(_residents) is not { } r)
            return;
        var newRole = r.RoleValue == UserRole.HouseAdmin ? UserRole.Resident : UserRole.HouseAdmin;
        if (Ui.Confirm(FindForm(), $"{r.Name} artık \"{DisplayText.Of(newRole)}\" olsun mu?"))
            await ChangeAsync(s => s.House.ChangeRoleAsync(Me, r.Id, newRole));
    }

    private async Task ToggleActiveAsync()
    {
        if (Ui.Selected<ResidentRow>(_residents) is not { } r)
            return;
        if (r.Active)
        {
            if (Ui.Confirm(FindForm(), $"{r.Name} pasife alınsın mı? Giriş yapamaz, görev ve giderlere eklenmez; geçmiş kayıtları korunur."))
                await ChangeAsync(s => s.House.DeactivateResidentAsync(Me, r.Id));
        }
        else
        {
            await ChangeAsync(s => s.House.ReactivateResidentAsync(Me, r.Id));
        }
    }

    private async Task EditRoomAsync(RoomRow? room)
    {
        using var dialog = new TextFieldsForm(room is null ? "Oda ekle" : "Odayı düzenle", ("Oda adı", room?.Name ?? ""), ("Kapasite", room?.CapacityValue.ToString() ?? "1"));
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            return;
        if (!int.TryParse(dialog.Values[1], out var capacity))
        {
            Ui.Warn(FindForm(), "Kapasite bir sayı olmalıdır.");
            return;
        }
        if (room is null)
            await ChangeAsync(async s => await s.House.AddRoomAsync(Me, dialog.Values[0], capacity));
        else
            await ChangeAsync(s => s.House.UpdateRoomAsync(Me, room.Id, dialog.Values[0], capacity));
    }

    private async Task DeleteRoomAsync()
    {
        if (Ui.Selected<RoomRow>(_rooms) is { } room && Ui.Confirm(FindForm(), $"\"{room.Name}\" silinsin mi?"))
            await ChangeAsync(s => s.House.DeleteRoomAsync(Me, room.Id));
    }

    private async Task AddCategoryAsync()
    {
        using var dialog = new TextFieldsForm("Kategori ekle", ("Kategori adı", ""));
        dialog.AddCheck("Varsayılan olarak ortak gider", true);
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await ChangeAsync(async s => await s.Expenses.AddCategoryAsync(Me, dialog.Values[0], dialog.Checked));
    }

    private async Task DeleteCategoryAsync()
    {
        if (Ui.Selected<CategoryRow>(_categories) is { } c && Ui.Confirm(FindForm(), $"\"{c.Name}\" kategorisi silinsin mi?"))
            await ChangeAsync(s => s.Expenses.DeleteCategoryAsync(Me, c.Id));
    }

    private async Task EditTemplateAsync(TemplateRow? row)
    {
        using var dialog = new TaskTemplateForm(row?.Id, row?.Name, row?.Description, row?.DifficultyValue ?? 2, row?.MinutesValue ?? 20, row?.RecurrenceValue ?? 7);
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await ReloadAsync();
    }

    private async Task DeleteTemplateAsync()
    {
        if (Ui.Selected<TemplateRow>(_templates) is { } t && Ui.Confirm(FindForm(), $"\"{t.Name}\" görevi silinsin mi?"))
            await ChangeAsync(s => s.Tasks.DeleteTemplateAsync(Me, t.Id));
    }

    private async Task TestAiAsync()
    {
        _aiResult.Text = "Yapay zekaya soruluyor...";
        _aiResult.ForeColor = Theme.TextMuted;
        try
        {
            var (result, response) = await Services.AiClient.SendForJsonAsync<Dictionary<string, string>>(new AiRequest
            {
                SystemPrompt = "Kısa ve Türkçe yanıt ver.",
                UserPrompt = "Bir öğrenci evi için tek cümlelik bir selamlama yaz. {\"message\": \"...\"} biçiminde JSON döndür."
            });
            _aiResult.Text = $"Bağlantı çalışıyor: {response.Provider} / {response.Model} ({response.DurationMs} ms)\n{result.GetValueOrDefault("message")}";
            _aiResult.ForeColor = Theme.Positive;
        }
        catch (AiServiceException ex)
        {
            _aiResult.Text = "Hata: " + ex.Message;
            _aiResult.ForeColor = Theme.Negative;
        }
    }

    private record ResidentRow(int Id, string Name, string Email, string Role, string Room, string State, UserRole RoleValue, bool Active, int? RoomId);
    private record RoomRow(int Id, string Name, string Capacity, string People, int CapacityValue);
    private record CategoryRow(int Id, string Name, string Shared);
    private record TemplateRow(int Id, string Name, string Difficulty, string Minutes, string Recurrence, string Points, string Description,
        int DifficultyValue, int MinutesValue, int RecurrenceValue);
}
