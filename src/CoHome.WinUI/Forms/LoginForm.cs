using CoHome.Business.Models;
using CoHome.WinUI.Common;
using CoHome.WinUI.Controls;

namespace CoHome.WinUI.Forms;

/// <summary>
/// Açılış ekranı: giriş yap ya da kayıt ol (yeni ev kur veya davet koduyla katıl).
/// Başarılı olursa oturum açılır ve pencere DialogResult.OK ile kapanır.
/// </summary>
public class LoginForm : Form
{
    private readonly TextBox _loginEmail = new() { Width = 300 };
    private readonly TextBox _loginPassword = new() { Width = 300, UseSystemPasswordChar = true };

    private readonly TextBox _regName = new() { Width = 300 };
    private readonly TextBox _regEmail = new() { Width = 300 };
    private readonly TextBox _regPassword = new() { Width = 300, UseSystemPasswordChar = true };
    private readonly RadioButton _regNewHouse = new() { Text = "Yeni ev kuruyorum", AutoSize = true, Checked = true };
    private readonly RadioButton _regJoin = new() { Text = "Davet koduyla bir eve katılıyorum", AutoSize = true };
    private readonly TextBox _regHouseName = new() { Width = 300 };
    private readonly TextBox _regHouseAddress = new() { Width = 300 };
    private readonly TextBox _regInviteCode = new() { Width = 300, CharacterCasing = CharacterCasing.Upper, Enabled = false };

    private readonly Button _loginButton;
    private readonly Button _registerButton;

    public LoginForm()
    {
        Text = "CoHome - Giriş";
        Font = Theme.Base;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(760, 520);
        BackColor = Color.White;

        // Sol: uygulamanın tanıtımı (renk geçişli zemin)
        var brand = new GradientPanel { Dock = DockStyle.Left, Width = 300, Padding = new Padding(30, 36, 24, 24) };
        brand.Controls.Add(new Label
        {
            Dock = DockStyle.Top, Height = 190, ForeColor = Color.FromArgb(224, 231, 255), Font = Theme.Base, BackColor = Color.Transparent,
            Text = "Öğrenci evleri için ortak yaşam asistanı.\n\n✓  Giderleri adil bölüşün\n✓  Ev işlerini adilce dağıtın\n✓  Fiş fotoğrafından gider oluşturun\n✓  Borçları en az ödemeyle kapatın\n✓  Aylık raporu PDF alın"
        });
        brand.Controls.Add(new Label
        {
            Dock = DockStyle.Top, Height = 64, Text = "CoHome", ForeColor = Color.White, BackColor = Color.Transparent,
            Font = new Font("Segoe UI Semibold", 28F)
        });
        brand.Controls.Add(new Label
        {
            Dock = DockStyle.Top, Height = 40, Text = Icons.Home, ForeColor = Color.White, BackColor = Color.Transparent,
            Font = Theme.IconFont(22F)
        });
        brand.Controls.Add(new Label
        {
            Dock = DockStyle.Bottom, Height = 60, ForeColor = Color.FromArgb(199, 210, 254), Font = Theme.Small, BackColor = Color.Transparent,
            Text = "Demo hesapları: ayse@cohome.demo (yönetici), burak@, can@, deniz@cohome.demo\nŞifre: Demo123!"
        });

        // Sağ: giriş ve kayıt sekmeleri
        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(18, 8) };
        _loginButton = Ui.Button("Giriş yap", async (_, _) => await LoginAsync(), primary: true);
        _registerButton = Ui.Button("Kayıt ol", async (_, _) => await RegisterAsync(), primary: true);
        tabs.TabPages.Add(BuildLoginPage());
        tabs.TabPages.Add(BuildRegisterPage());
        tabs.SelectedIndexChanged += (_, _) => AcceptButton = tabs.SelectedIndex == 0 ? _loginButton : _registerButton;

        var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 28, 28, 20), BackColor = Color.White };
        right.Controls.Add(tabs);
        Controls.Add(right);
        Controls.Add(brand);
        AcceptButton = _loginButton;

        _regNewHouse.CheckedChanged += (_, _) =>
        {
            _regHouseName.Enabled = _regHouseAddress.Enabled = _regNewHouse.Checked;
            _regInviteCode.Enabled = !_regNewHouse.Checked;
        };
    }

    private TabPage BuildLoginPage()
    {
        var page = new TabPage("Giriş yap") { Padding = new Padding(20), BackColor = Color.White };
        var flow = Column();
        flow.Controls.Add(Ui.Section("Hesabınıza giriş yapın"));
        flow.Controls.Add(Ui.Text("E-posta"));
        flow.Controls.Add(_loginEmail);
        flow.Controls.Add(Ui.Text("Şifre"));
        flow.Controls.Add(_loginPassword);
        _loginButton.Margin = new Padding(3, 16, 3, 3);
        flow.Controls.Add(_loginButton);
        page.Controls.Add(flow);
        return page;
    }

    private TabPage BuildRegisterPage()
    {
        var page = new TabPage("Kayıt ol") { Padding = new Padding(20), BackColor = Color.White, AutoScroll = true };
        var flow = Column();
        flow.Controls.Add(Ui.Text("Ad soyad"));
        flow.Controls.Add(_regName);
        flow.Controls.Add(Ui.Text("E-posta"));
        flow.Controls.Add(_regEmail);
        flow.Controls.Add(Ui.Text("Şifre (en az 6 karakter, harf ve rakam)"));
        flow.Controls.Add(_regPassword);
        flow.Controls.Add(_regNewHouse);
        flow.Controls.Add(Ui.Text("Ev adı"));
        flow.Controls.Add(_regHouseName);
        flow.Controls.Add(Ui.Text("Adres (isteğe bağlı)"));
        flow.Controls.Add(_regHouseAddress);
        flow.Controls.Add(_regJoin);
        flow.Controls.Add(Ui.Text("Davet kodu"));
        flow.Controls.Add(_regInviteCode);
        _registerButton.Margin = new Padding(3, 12, 3, 3);
        flow.Controls.Add(_registerButton);
        page.Controls.Add(flow);
        return page;
    }

    private static FlowLayoutPanel Column() => new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoScroll = true
    };

    private async Task LoginAsync()
    {
        await RunAsync(_loginButton, async () =>
        {
            await using var scope = AppHost.Services.CreateScope();
            var user = await scope.Auth.LoginAsync(_loginEmail.Text, _loginPassword.Text);
            AppHost.Session.SignIn(user);
        });
    }

    private async Task RegisterAsync()
    {
        await RunAsync(_registerButton, async () =>
        {
            var request = new RegisterRequest
            {
                FullName = _regName.Text,
                Email = _regEmail.Text,
                Password = _regPassword.Text,
                HouseName = _regNewHouse.Checked ? _regHouseName.Text : null,
                HouseAddress = _regNewHouse.Checked ? _regHouseAddress.Text : null,
                InviteCode = _regJoin.Checked ? _regInviteCode.Text : null
            };

            await using var scope = AppHost.Services.CreateScope();
            var user = await scope.Auth.RegisterAsync(request);
            AppHost.Session.SignIn(user);
        });
    }

    private async Task RunAsync(Button button, Func<Task> action)
    {
        button.Enabled = false;
        UseWaitCursor = true;
        try
        {
            await action();
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(this, ex);
        }
        finally
        {
            UseWaitCursor = false;
            button.Enabled = true;
        }
    }
}
