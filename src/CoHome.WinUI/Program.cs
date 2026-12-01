using CoHome.DataAccess;
using CoHome.WinUI.Forms;
using Microsoft.EntityFrameworkCore;

namespace CoHome.WinUI;

static class Program
{
    /// <summary>
    /// Uygulamanın giriş noktası: veritabanını hazırlar, sonra giriş ekranı ve ana pencere döngüsü.
    /// "Çıkış yap" denince giriş ekranına dönülür; pencere kapatılınca uygulama biter.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show("Beklenmeyen bir hata oluştu:\n\n" + e.Exception.Message, "CoHome",
                MessageBoxButtons.OK, MessageBoxIcon.Error);

        try
        {
            // Veritabanı yoksa oluşturulur, eksik migration varsa uygulanır.
            using var db = CreateDbContext();
            db.Database.Migrate();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Veritabanına bağlanılamadı. SQL Server LocalDB'nin kurulu olduğundan emin olun.\n\n" + ex.Message,
                "CoHome", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        AppHost.Initialize();

        while (true)
        {
            using (var login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK)
                    return;
            }

            bool logout;
            using (var main = new MainForm())
            {
                main.ShowDialog();
                logout = main.LogoutRequested;
            }

            AppHost.Session.SignOut();
            if (!logout)
                return;
        }
    }

    public static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(AppConfig.ConnectionString)
            .Options;

        return new AppDbContext(options);
    }
}
