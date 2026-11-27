using System.Data;
using Microsoft.Data.SqlClient;

namespace Orders.Dal;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly SqlConnection connection;
    private SqlTransaction? transaction;
    public ICustomerRepository Customers { get; }
    public IOrderRepository Orders { get; }
    public IGameSnapshotRepository Games { get; }
    public IOrderItemRepository Items { get; }

    public UnitOfWork(string connectionString)
    {
        connection = new SqlConnection(connectionString);
        Customers = new CustomerRepository(connection, () => transaction);
        Orders = new OrderRepository(connection, () => transaction);
        Games = new GameSnapshotRepository(connection, () => transaction);
        Items = new OrderItemRepository(connection, () => transaction);
    }

    public async Task BeginTransactionAsync(CancellationToken ct)
    {
        if (transaction is not null) throw new InvalidOperationException("Transaction already active.");
        if (connection.State != ConnectionState.Open) await connection.OpenAsync(ct);
        transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
    }
    public async Task CommitAsync(CancellationToken ct)
    {
        var active = transaction ?? throw new InvalidOperationException("No active transaction.");
        ct.ThrowIfCancellationRequested();
        await active.CommitAsync(CancellationToken.None);
        transaction = null;
        await active.DisposeAsync();
    }
    public async Task RollbackAsync()
    {
        var active = transaction;
        transaction = null;
        if (active is null) return;
        try { if (active.Connection is not null) await active.RollbackAsync(CancellationToken.None); }
        finally { await active.DisposeAsync(); }
    }
    public async ValueTask DisposeAsync()
    {
        try { await RollbackAsync(); }
        finally { await connection.DisposeAsync(); }
    }
}
