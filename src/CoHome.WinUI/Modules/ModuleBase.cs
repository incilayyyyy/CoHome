using System.ComponentModel;
using CoHome.Business.Application;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Modules;

/// <summary>
/// Ana penceredeki her sayfanın (modülün) taban sınıfı. Modül kendi verisini yükler,
/// servis çağrılarını <see cref="RunAsync"/> ile yapar; hata gösterme ve bekleme imleci burada yönetilir.
/// Ana pencere modülleri yalnızca bu sınıf üzerinden tanır, bu yüzden yeni bir modül eklemek
/// ana pencerede değişiklik gerektirmez (yalnızca <see cref="ModuleCatalog"/>'a bir satır).
/// </summary>
public abstract class ModuleBase : UserControl
{
    private bool _busy;

    protected ModuleBase()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        Font = Theme.Base;
        Padding = new Padding(20, 16, 20, 16);
    }

    /// <summary>Menüde ve sayfa başlığında görünen ad.</summary>
    public abstract string Title { get; }

    protected static ServiceFactory Services => AppHost.Services;

    protected static UserSession Session => AppHost.Session;

    protected static int Me => AppHost.Session.RequireUserId();

    /// <summary>Başka bir modüle geçmek için (ör. ana sayfadan Görevler'e). Ana pencere atar.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<string>? Navigate { get; set; }

    /// <summary>Modül her açıldığında çağrılır; verileri yeniden yükler.</summary>
    public async Task ReloadAsync() => await RunAsync(LoadDataAsync);

    /// <summary>Modülün verilerini servislerden okuyup ekrana basar.</summary>
    protected abstract Task LoadDataAsync();

    /// <summary>
    /// Bir işlemi çalıştırır: bekleme imleci gösterir, iş kuralı hatalarını kullanıcıya gösterir.
    /// İşlem başarılı olduysa true döner.
    /// </summary>
    protected async Task<bool> RunAsync(Func<Task> action)
    {
        if (_busy)
            return false;

        _busy = true;
        UseWaitCursor = true;
        try
        {
            await action();
            return true;
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(FindForm(), ex);
            return false;
        }
        finally
        {
            UseWaitCursor = false;
            _busy = false;
        }
    }

    /// <summary>Yeni bir servis kapsamı açıp işlemi onunla çalıştırır.</summary>
    protected Task<bool> WithServicesAsync(Func<ServiceScope, Task> action) =>
        RunAsync(async () =>
        {
            await using var scope = Services.CreateScope();
            await action(scope);
        });

    /// <summary>Bir değişiklik yapar, başarılıysa modülü yeniler.</summary>
    protected async Task ChangeAsync(Func<ServiceScope, Task> action, string? successMessage = null)
    {
        if (await WithServicesAsync(action))
        {
            if (successMessage is not null)
                Ui.Info(FindForm(), successMessage);
            await ReloadAsync();
        }
    }

    /// <summary>Başlık + araç çubuğu + içerik düzenini kurar.</summary>
    protected FlowLayoutPanel BuildLayout(Control content)
    {
        var toolbar = Ui.Toolbar();
        var title = Ui.Title(Title);
        title.Dock = DockStyle.Top;
        content.Dock = DockStyle.Fill;

        Controls.Add(content);
        Controls.Add(toolbar);
        Controls.Add(title);
        return toolbar;
    }
}
