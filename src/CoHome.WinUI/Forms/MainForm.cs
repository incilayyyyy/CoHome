using CoHome.WinUI.Common;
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
        Padding = new Padding(0, 8, 0, 0)
    };
    private readonly Label _houseLabel = new() { AutoSize = true, Font = Theme.Section, ForeColor = Theme.PrimaryDark };
    private readonly Label _userLabel = new() { AutoSize = true, ForeColor = Theme.TextMuted };
    private readonly Label _aiLabel = new() { AutoSize = true, Font = Theme.Small };

    private readonly Dictionary<string, ModuleBase> _modules = new();
    private readonly Dictionary<string, Button> _menuButtons = new();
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
        var sidebar = new Panel { Dock = DockStyle.Left, Width = 220, BackColor = Theme.Sidebar };
        var logo = new Label
        {
            Text = "CoHome", Dock = DockStyle.Top, Height = 64, ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 18F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(20, 0, 0, 0)
        };

        var session = AppHost.Session;
        foreach (var module in ModuleCatalog.All.Where(m => !m.AdminOnly || session.IsAdmin))
        {
            var button = new Button
            {
                Text = $"  {module.Icon}   {module.MenuText}",
                Width = 220, Height = 44, Margin = new Padding(0),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.FromArgb(226, 232, 240), BackColor = Theme.Sidebar,
                TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 10.5F), Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
            var key = module.Key;
            button.Click += async (_, _) => await ShowModuleAsync(key);
            _menuButtons[key] = button;
            _menu.Controls.Add(button);
        }

        var logout = new Button
        {
            Text = "  ⎋   Çıkış yap", Dock = DockStyle.Bottom, Height = 44, FlatStyle = FlatStyle.Flat,
            ForeColor = Color.FromArgb(203, 213, 225), BackColor = Theme.Sidebar, TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand, UseVisualStyleBackColor = false
        };
        logout.FlatAppearance.BorderSize = 0;
        logout.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
        logout.Click += (_, _) =>
        {
            LogoutRequested = true;
            Close();
        };

        sidebar.Controls.Add(_menu);
        sidebar.Controls.Add(logout);
        sidebar.Controls.Add(logo);
        return sidebar;
    }

    private Control BuildHeader()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.White, Padding = new Padding(20, 10, 20, 8) };
        header.Paint += (_, e) => e.Graphics.DrawLine(new Pen(Theme.Border), 0, header.Height - 1, header.Width, header.Height - 1);

        var session = AppHost.Session;
        _userLabel.Text = $"{session.FullName}  ·  {(session.IsAdmin ? "Ev yöneticisi" : "Sakin")}";
        _aiLabel.Text = AppHost.Services.IsDemoAi
            ? "Yapay zeka: demo modu (API anahtarı yok)"
            : $"Yapay zeka: {AppHost.Services.AiClient.ProviderName}";
        _aiLabel.ForeColor = AppHost.Services.IsDemoAi ? Theme.Warning : Theme.Positive;

        var left = new FlowLayoutPanel { Dock = DockStyle.Left, FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        left.Controls.Add(_houseLabel);
        left.Controls.Add(_userLabel);
        var right = new FlowLayoutPanel { Dock = DockStyle.Right, FlowDirection = FlowDirection.TopDown, AutoSize = true, Padding = new Padding(0, 12, 0, 0) };
        right.Controls.Add(_aiLabel);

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
        foreach (var (menuKey, button) in _menuButtons)
        {
            var selected = menuKey == key;
            button.BackColor = selected ? Theme.SidebarSelected : Theme.Sidebar;
            button.ForeColor = selected ? Color.White : Color.FromArgb(226, 232, 240);
        }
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
