using CoHome.DataAccess.Seed;
using CoHome.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoHome.DataAccess;

/// <summary>
/// Uygulamanın veritabanı bağlantısı. Her DbSet bir tabloya karşılık gelir.
/// Tablo ayarları Configurations klasöründeki sınıflarda tutulur.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<House> Houses => Set<House>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Availability> Availabilities => Set<Availability>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseItem> ExpenseItems => Set<ExpenseItem>();
    public DbSet<ExpenseShare> ExpenseShares => Set<ExpenseShare>();
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<TaskTemplate> TaskTemplates => Set<TaskTemplate>();
    public DbSet<TaskAssignment> TaskAssignments => Set<TaskAssignment>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<ShoppingItem> ShoppingItems => Set<ShoppingItem>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<MediationResult> MediationResults => Set<MediationResult>();
    public DbSet<HarmonyScore> HarmonyScores => Set<HarmonyScore>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Tüm para alanları decimal(18,2) olsun.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);

        // Enum'lar veritabanında okunabilir olsun diye metin olarak saklanır.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Bu projedeki tüm IEntityTypeConfiguration sınıflarını uygula.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Varsayılan silme davranışı Restrict: bir kayıt silinince bağlı kayıtlar sessizce silinmesin.
        // (Gider kalemleri ve payları kendi ayarlarında Cascade olarak açıkça belirtildi.)
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            if (foreignKey.DeleteBehavior == DeleteBehavior.Cascade && !foreignKey.IsOwnership
                && foreignKey.PrincipalEntityType.ClrType != typeof(Expense))
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }

        // Demo için örnek ev verisi.
        DemoDataSeeder.Seed(modelBuilder);
    }
}
