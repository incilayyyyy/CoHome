namespace CoHome.WinUI.Modules;

/// <summary>Menüdeki bir modülün tanımı: anahtar, menü yazısı, simge ve modülü oluşturan fonksiyon.</summary>
public record ModuleInfo(string Key, string MenuText, string Icon, Func<ModuleBase> Create, bool AdminOnly = false);

/// <summary>
/// Uygulamadaki modüllerin listesi. Yeni bir özellik eklemek için ModuleBase'ten türeyen bir sınıf yazıp
/// buraya bir satır eklemek yeterlidir; ana pencere menüyü bu listeden kurar.
/// </summary>
public static class ModuleCatalog
{
    public static IReadOnlyList<ModuleInfo> All { get; } = new List<ModuleInfo>
    {
        new(ModuleKeys.Dashboard, "Ana sayfa", "⌂", () => new DashboardModule()),
        new(ModuleKeys.Expenses, "Giderler", "₺", () => new ExpensesModule()),
        new(ModuleKeys.Balances, "Bakiyeler", "⇄", () => new BalancesModule()),
        new(ModuleKeys.Tasks, "Görevler", "✓", () => new TasksModule()),
        new(ModuleKeys.Inventory, "Stok ve alışveriş", "☰", () => new InventoryModule()),
        new(ModuleKeys.Posts, "Duyurular", "✉", () => new PostsModule()),
        new(ModuleKeys.Reports, "Rapor ve skor", "▤", () => new ReportsModule()),
        new(ModuleKeys.House, "Ev ayarları", "⚙", () => new HouseModule())
    };
}
