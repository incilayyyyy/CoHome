using System.Linq.Expressions;
using CoHome.Entities.Common;
using Microsoft.EntityFrameworkCore;

namespace CoHome.DataAccess.Repositories;

/// <summary>
/// IRepository'nin EF Core ile yazılmış genel (generic) uygulaması.
/// 17 tablonun hepsi için ayrı ayrı sınıf yazmak yerine tek sınıf kullanılır.
/// </summary>
public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly AppDbContext Context;
    protected readonly DbSet<T> Set;

    public Repository(AppDbContext context)
    {
        Context = context;
        Set = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(int id) => await Set.FindAsync(id);

    public Task<List<T>> GetAllAsync() => Set.ToListAsync();

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) => Set.Where(predicate).ToListAsync();

    public Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate) => Set.FirstOrDefaultAsync(predicate);

    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate) => Set.AnyAsync(predicate);

    public Task<int> CountAsync(Expression<Func<T, bool>> predicate) => Set.CountAsync(predicate);

    public IQueryable<T> Query() => Set;

    public void Add(T entity) => Set.Add(entity);

    public void Update(T entity) => Set.Update(entity);

    public void Remove(T entity) => Set.Remove(entity);
}
