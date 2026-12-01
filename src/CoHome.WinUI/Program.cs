using CoHome.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace CoHome.WinUI;

static class Program
{
    /// <summary>
    /// Uygulamanın giriş noktası.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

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
        Application.Run(new DatabaseCheckForm());
    }

    public static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(AppConfig.ConnectionString)
            .Options;

        return new AppDbContext(options);
    }
}
