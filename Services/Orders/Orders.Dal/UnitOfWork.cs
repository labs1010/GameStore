using System.Data;
using Dapper;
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
    public async Task<string> ApplyGameSnapshotAsync(Guid eventId, long gameId, string name, decimal price, byte[] sourceVersion, bool isDeleted, CancellationToken ct)
    {
        var tx = transaction ?? throw new InvalidOperationException("Transaction required.");
        CommandDefinition Cmd(string sql, object args) => new(sql, args, tx, commandTimeout: 30, cancellationToken: ct);
        if (await connection.ExecuteScalarAsync<int>(Cmd("SELECT COUNT(*) FROM dbo.ProcessedEvents WITH (UPDLOCK,HOLDLOCK) WHERE EventId=@eventId", new { eventId })) > 0) return "Duplicate";
        await connection.ExecuteAsync(Cmd("INSERT dbo.ProcessedEvents(EventId) VALUES (@eventId)", new { eventId }));
        var args = new { gameId, name, price, sourceVersion, isDeleted };
        var current = await connection.ExecuteScalarAsync<byte[]?>(Cmd("SELECT SourceVersion FROM dbo.GameSnapshots WITH (UPDLOCK,HOLDLOCK) WHERE GameId=@gameId", args));
        if (current is not null && current.AsSpan().SequenceCompareTo(sourceVersion) >= 0) return "Stale";
        if (current is null)
            await connection.ExecuteAsync(Cmd("INSERT dbo.GameSnapshots(GameId,Name,Price,SourceVersion,IsDeleted) VALUES (@gameId,@name,@price,@sourceVersion,@isDeleted)", args));
        else
            await connection.ExecuteAsync(Cmd("UPDATE dbo.GameSnapshots SET Name=@name,Price=@price,SourceVersion=@sourceVersion,IsDeleted=@isDeleted WHERE GameId=@gameId", args));
        return "Applied";
    }
    public async ValueTask DisposeAsync()
    {
        try { await RollbackAsync(); }
        finally { await connection.DisposeAsync(); }
    }
}
