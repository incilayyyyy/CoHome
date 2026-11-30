using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CoHome.DataAccess;

/// <summary>
/// Migration komutları (Add-Migration, Update-Database) çalışırken DbContext'i bu sınıf oluşturur.
/// Uygulama çalışırken kullanılmaz.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("COHOME_CONNECTION")
                               ?? DatabaseDefaults.LocalDbConnectionString;

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new AppDbContext(options);
    }
}
