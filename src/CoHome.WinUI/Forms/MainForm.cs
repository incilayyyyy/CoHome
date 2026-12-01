using CoHome.WinUI.Common;
using CoHome.WinUI.Controls;
using CoHome.WinUI.Modules;

namespace CoHome.WinUI.Forms;

/// <summary>
/// Ana pencere: solda modül menüsü, üstte ev ve kullanıcı bilgisi, ortada seçili modül.
/// Modüller ilk açıldıklarında oluşturulur ve saklanır; her açılışta verileri yenilenir.
/// </summary>
public class MainForm : Form
{
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = Theme.Background };
    private readonly FlowLayoutPanel _menu = new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        Padding = new Padding(0, 4, 0, 0),
        BackColor = Theme.Sidebar
    };
    private readonly Label _houseLabel = new() { AutoSize = true, Font = Theme.Section, ForeColor = Theme.Text, Margin = new Padding(0, 2, 0, 0) };
    private readonly Label _userLabel = new() { AutoSize = true, ForeColor = Theme.TextMuted, Margin = new Padding(0) };

    private readonly Dictionary<string, ModuleBase> _modules = new();
    private readonly Dictionary<string, SidebarItem> _menuButtons = new();
    private string? _currentKey;

    public MainForm()
    {
        Text = "CoHome";
        Font = Theme.Base;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1280, 800);
        MinimumSize = new Size(1024, 640);
        WindowState = FormWindowState.Maximized;
        BackColor = Theme.Background;

        Controls.Add(_content);
        Controls.Add(BuildHeader());
        Controls.Add(BuildSidebar());

        Load += async (_, _) => await ShowModuleAsync(ModuleKeys.Dashboard);
    }

    /// <summary>Kullanıcı "Çıkış yap" dediyse true; Program giriş ekranına döner.</summary>
    public bool LogoutRequested { get; private set; }

    private Control BuildSidebar()
    {
        var sidebar = new Panel { Dock = DockStyle.Left, Width = 236, BackColor = Theme.Sidebar };

        // Logo: renkli kare içinde ev simgesi + uygulama adı
        var logo = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Theme.Sidebar };
        logo.Paint += (_, e) =>
        {
            var g = e.Graphics;
            Drawing.Smooth(g);
            var box = new Rectangle(22, 20, 38, 38);
            using (var path = Drawing.RoundedRect(box, 10))
            using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(box, Theme.Accent(5), Theme.Primary, 45F))
                g.FillPath(brush, path);
            using (var icon = Theme.IconFont(15F))
                Drawing.Text(g, Icons.Home, icon, Color.White, box, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            using var font = new Font("Segoe UI Semibold", 17F);
            Drawing.Text(g, "CoHome", font, Color.White, new Rectangle(70, 18, 150, 42));
        };

        var caption = new Label
        {
            Text = "MENÜ", Dock = DockStyle.Top, Height = 28, ForeColor = Color.FromArgb(129, 140, 248),
            Font = Theme.SmallBold, Padding = new Padding(26, 8, 0, 0), BackColor = Theme.Sidebar
        };

        var session = AppHost.Session;
        foreach (var module in ModuleCatalog.All.Where(m => !m.AdminOnly || session.IsAdmin))
        {
            var item = new SidebarItem(module.Icon, module.MenuText) { Width = sidebar.Width - 24 };
            var key = module.Key;
            item.Click += async (_, _) => await ShowModuleAsync(key);
            _menuButtons[key] = item;
            _menu.Controls.Add(item);
        }

        // Alt kısım: oturum açan kişi ve çıkış
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 124, BackColor = Theme.Sidebar, Padding = new Padding(12, 0, 12, 12) };
        var userBox = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Theme.Sidebar };
        userBox.Paint += (_, e) =>
        {
            var g = e.Graphics;
            Drawing.Smooth(g);
            using (var path = Drawing.RoundedRect(new RectangleF(0, 4, userBox.Width - 1, userBox.Height - 9), 10))
            using (var brush = new SolidBrush(Theme.SidebarHover))
                g.FillPath(brush, path);
            Drawing.Avatar(g, new Rectangle(10, 14, 34, 34), session.FullName, Drawing.ColorFor(session.FullName));
            Drawing.Text(g, session.FullName, Theme.Bold, Color.White, new Rectangle(54, 13, userBox.Width - 60, 20));
            Drawing.Text(g, session.IsAdmin ? "Ev yöneticisi" : "Sakin", Theme.Small, Theme.SidebarText, new Rectangle(54, 32, userBox.Width - 60, 18));
        };
        var logout = new SidebarItem(Icons.Power, "Çıkış yap") { Dock = DockStyle.Bottom, Margin = new Padding(0) };
        logout.Click += (_, _) =>
        {
            LogoutRequested = true;
            Close();
        };
        footer.Controls.Add(userBox);
        footer.Controls.Add(logout);

        sidebar.Controls.Add(_menu);
        sidebar.Controls.Add(footer);
        sidebar.Controls.Add(caption);
        sidebar.Controls.Add(logo);
        return sidebar;
    }

    private Control BuildHeader()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = Color.White, Padding = new Padding(24, 12, 24, 10) };
        header.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        };

        var session = AppHost.Session;
        _userLabel.Text = $"{session.FullName}  ·  {(session.IsAdmin ? "Ev yöneticisi" : "Sakin")}";
        var aiPill = AppHost.Services.IsDemoAi
            ? Ui.Pill("●  Yapay zeka: demo modu", Theme.Warning)
            : Ui.Pill($"●  Yapay zeka: {AppHost.Services.AiClient.ProviderName}", Theme.Positive);
        new ToolTip().SetToolTip(aiPill, AppHost.Services.IsDemoAi
            ? "API anahtarı bulunamadı; yapay zeka özellikleri örnek cevaplarla çalışıyor."
            : "Yapay zeka özellikleri gerçek modele bağlı.");

        var left = new FlowLayoutPanel { Dock = DockStyle.Left, FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, BackColor = Color.White };
        left.Controls.Add(_houseLabel);
        left.Controls.Add(_userLabel);

        var avatar = new Panel { Size = new Size(40, 40), Margin = new Padding(14, 2, 0, 0), BackColor = Color.White };
        avatar.Paint += (_, e) =>
        {
            Drawing.Smooth(e.Graphics);
            Drawing.Avatar(e.Graphics, new Rectangle(1, 1, 37, 37), session.FullName, Drawing.ColorFor(session.FullName));
        };
        aiPill.Margin = new Padding(0, 9, 0, 0);
        var right = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = Color.White };
        right.Controls.Add(aiPill);
        right.Controls.Add(avatar);

        header.Controls.Add(left);
        header.Controls.Add(right);
        return header;
    }

    /// <summary>Ev adı gibi başlık bilgileri değiştiğinde (ör. ayarlardan) çağrılır.</summary>
    public void SetHouseName(string name) => _houseLabel.Text = name;

    public async Task ShowModuleAsync(string key)
    {
        var info = ModuleCatalog.All.FirstOrDefault(m => m.Key == key);
        if (info is null || (info.AdminOnly && !AppHost.Session.IsAdmin))
            return;

        if (!_modules.TryGetValue(key, out var module))
        {
            module = info.Create();
            module.Navigate = k => _ = ShowModuleAsync(k);
            _modules[key] = module;
        }

        if (_currentKey != key)
        {
            _content.SuspendLayout();
            _content.Controls.Clear();
            _content.Controls.Add(module);
            _content.ResumeLayout();
            _currentKey = key;
            HighlightMenu(key);
            Text = $"CoHome - {info.MenuText}";
        }

        await module.ReloadAsync();
    }

    private void HighlightMenu(string key)
    {
        foreach (var (menuKey, item) in _menuButtons)
            item.Selected = menuKey == key;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            await using var scope = AppHost.Services.CreateScope();
            var house = await scope.House.GetHouseAsync(AppHost.Session.UserId);
            SetHouseName(house.Name);
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(this, ex);
        }
    }

    /// <summary>Kapanırken modülleri temizler.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        foreach (var module in _modules.Values)
            module.Dispose();
        base.OnFormClosed(e);
    }
}
