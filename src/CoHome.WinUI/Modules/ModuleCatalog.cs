using CoHome.WinUI.Common;

namespace CoHome.WinUI.Modules;

/// <summary>Menüdeki bir modülün tanımı: anahtar, menü yazısı, simge (<see cref="Icons"/>) ve modülü oluşturan fonksiyon.</summary>
public record ModuleInfo(string Key, string MenuText, string Icon, Func<ModuleBase> Create, bool AdminOnly = false);

/// <summary>
/// Uygulamadaki modüllerin listesi. Yeni bir özellik eklemek için ModuleBase'ten türeyen bir sınıf yazıp
/// buraya bir satır eklemek yeterlidir; ana pencere menüyü bu listeden kurar.
/// </summary>
public static class ModuleCatalog
{
    public static IReadOnlyList<ModuleInfo> All { get; } = new List<ModuleInfo>
    {
        new(ModuleKeys.Dashboard, "Ana sayfa", Icons.Home, () => new DashboardModule()),
        new(ModuleKeys.Expenses, "Giderler", Icons.Card, () => new ExpensesModule()),
        new(ModuleKeys.Balances, "Bakiyeler", Icons.Swap, () => new BalancesModule()),
        new(ModuleKeys.Tasks, "Görevler", Icons.Tasks, () => new TasksModule()),
        new(ModuleKeys.Inventory, "Stok ve alışveriş", Icons.Cart, () => new InventoryModule()),
        new(ModuleKeys.Posts, "Duyurular", Icons.Message, () => new PostsModule()),
        new(ModuleKeys.Reports, "Rapor ve skor", Icons.Chart, () => new ReportsModule()),
        new(ModuleKeys.House, "Ev ayarları", Icons.Settings, () => new HouseModule())
    };
}
