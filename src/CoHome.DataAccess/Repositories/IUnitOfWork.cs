using CoHome.Entities.Common;

namespace CoHome.DataAccess.Repositories;

/// <summary>
/// Bir iş adımındaki tüm değişiklikleri tek seferde kaydeder.
/// Örneğin gider ve payları ya hep birlikte kaydedilir ya da hiçbiri kaydedilmez.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IRepository<T> Repository<T>() where T : BaseEntity;

    Task<int> SaveChangesAsync();
}
