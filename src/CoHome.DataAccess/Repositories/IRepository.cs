using System.Linq.Expressions;
using CoHome.Entities.Common;

namespace CoHome.DataAccess.Repositories;

/// <summary>
/// Her varlık için ortak veri erişim işlemleri. T yalnızca BaseEntity'den türeyen bir sınıf olabilir.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id);

    Task<List<T>> GetAllAsync();

    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);

    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate);

    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate);

    Task<int> CountAsync(Expression<Func<T, bool>> predicate);

    /// <summary>Include, sıralama gibi özel sorgular için.</summary>
    IQueryable<T> Query();

    void Add(T entity);

    void Update(T entity);

    void Remove(T entity);
}
