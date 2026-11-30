using CoHome.DataAccess;
using CoHome.DataAccess.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CoHome.Tests.TestInfrastructure;

/// <summary>
/// Her test için bellekte (in-memory) çalışan boş bir SQLite veritabanı kurar ve demo evin verisini yükler.
/// Testler gerçek LocalDB'ye dokunmaz, birbirini de etkilemez.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    // Demo evdeki sakinlerin Id'leri (DemoDataSeeder ile aynı)
    public const int Ayse = 1;   // ev yöneticisi
    public const int Burak = 2;
    public const int Can = 3;
    public const int Deniz = 4;

    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    /// <summary>Her çağrıda yeni bir DbContext ile UnitOfWork; gerçek uygulamadaki gibi.</summary>
    public IUnitOfWork CreateUnitOfWork() => new UnitOfWork(CreateContext());

    public void Dispose() => _connection.Dispose();
}
