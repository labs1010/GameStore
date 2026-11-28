using Microsoft.EntityFrameworkCore;
namespace Catalog.Dal.Repositories;
public interface IGenericRepository<T> where T : class
{
    Task AddAsync(T entity, CancellationToken ct = default);
    Task<T?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<T?> GetByKeyAsync(object[] keys, CancellationToken ct = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
    void Update(T entity);
    void Delete(T entity);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
public class GenericRepository<T>(AppDbContext context) : IGenericRepository<T> where T : class
{
    protected AppDbContext Context { get; } = context;
    protected DbSet<T> Set { get; } = context.Set<T>();
    public async Task AddAsync(T entity, CancellationToken ct = default) => await Set.AddAsync(entity, ct);
    public Task<T?> GetByIdAsync(long id, CancellationToken ct = default) => GetByKeyAsync([id], ct);
    public async Task<T?> GetByKeyAsync(object[] keys, CancellationToken ct = default) => await Set.FindAsync(keys, ct);
    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default) => await Set.AsNoTracking().ToListAsync(ct);
    public void Update(T entity) => Set.Update(entity);
    public void Delete(T entity) => Set.Remove(entity);
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => Context.SaveChangesAsync(ct);
}
