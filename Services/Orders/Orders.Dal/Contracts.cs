using Orders.Domain;

namespace Orders.Dal;

// Shared read operations valid for both the aggregate and the read-only projection.
public interface IGenericRepository<T> where T : class
{
    Task<T?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
}

// Mutation requires a typed aggregate and its concurrency/audit fields; never expose raw table writes.
public interface IMutableRepository<T> : IGenericRepository<T> where T : class
{
    Task<long> AddAsync(T entity, CancellationToken ct = default);
    Task UpdateAsync(T entity, CancellationToken ct = default);
    Task DeleteAsync(T entity, CancellationToken ct = default);
}

public interface IGameSnapshotRepository : IGenericRepository<GameSnapshot> { }

public interface IOrderRepository : IMutableRepository<Order>
{
    Task<Order?> GetWithItemsAsync(long id, CancellationToken ct);
    Task<Order> GetAggregateAsync(long id, CancellationToken ct);
    Task<long> AddAsync(long customerId, string actor, CancellationToken ct);
    Task UpdateAsync(long id, byte[] version, string email, string? comment, string actor, CancellationToken ct);
    Task ChangeStatusAsync(long id, byte[] version, OrderStatus status, string actor, CancellationToken ct);
    Task DeleteAsync(long id, byte[] version, string actor, CancellationToken ct);
}
public interface IOrderItemRepository
{
    Task AddAsync(long id, byte[] version, long gameId, int quantity, string actor, CancellationToken ct);
}

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(long id, CancellationToken ct);
    Task<Customer?> FindByEmailAsync(string email, CancellationToken ct);
    Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken ct);
    Task<long> AddAsync(string name, string email, CancellationToken ct);
    Task<bool> ChangeAsync(long id, byte[] version, string name, string email, bool delete, CancellationToken ct);
}

public interface IUnitOfWork : IAsyncDisposable
{
    ICustomerRepository Customers { get; }
    IOrderRepository Orders { get; }
    IGameSnapshotRepository Games { get; }
    IOrderItemRepository Items { get; }
    Task BeginTransactionAsync(CancellationToken ct);
    Task CommitAsync(CancellationToken ct);
    Task RollbackAsync();
}
