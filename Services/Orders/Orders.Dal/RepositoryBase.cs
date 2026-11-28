using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Orders.Domain;

namespace Orders.Dal;

public abstract class RepositoryBase(SqlConnection connection, Func<SqlTransaction?> current)
{
    protected SqlConnection Connection => connection;
    protected SqlTransaction? Transaction => current();
    protected async Task EnsureOpenAsync(CancellationToken ct)
    {
        if (Connection.State != ConnectionState.Open) await Connection.OpenAsync(ct);
    }
    protected CommandDefinition Command(string sql, object? args, CancellationToken ct,
        CommandType type = CommandType.Text) =>
        new(sql, args, Transaction, commandTimeout: 30, commandType: type, cancellationToken: ct);

    protected static async Task<T> TranslateAsync<T>(Func<Task<T>> action)
    {
        try { return await action(); }
        catch (SqlException ex)
        {
            DomainException? mapped = ex.Number switch
            {
                51001 or 51006 or 51008 => new ValidationException("Некоректні параметри операції."),
                51002 or 51005 or 51010 => new NotFoundException("Запитаний ресурс відсутній."),
                2601 or 2627 => new BusinessConflictException("Значення вже використано."),
                51003 => new BusinessConflictException("Версія застаріла. Оновіть дані."),
                51004 or 51009 or 51011 or 51012 => new BusinessConflictException("Стан замовлення забороняє операцію."),
                _ => null
            };
            if (mapped is null) throw;
            throw mapped;
        }
    }

    protected async Task ExecuteProcedureAsync(string name, object args, CancellationToken ct)
    {
        await EnsureOpenAsync(ct);
        await TranslateAsync(() => Connection.ExecuteAsync(Command(name, args, ct, CommandType.StoredProcedure)));
    }
}

public abstract class BaseDapperRepository<T>(SqlConnection c, Func<SqlTransaction?> tx,
    string source, string key, string filter) : RepositoryBase(c, tx), IGenericRepository<T> where T : class
{
    public async Task<T?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await EnsureOpenAsync(ct);
        return await Connection.QuerySingleOrDefaultAsync<T>(Command(
            $"SELECT * FROM {source} WHERE {filter} AND {key}=@id", new { id }, ct));
    }

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default)
    {
        await EnsureOpenAsync(ct);
        return (await Connection.QueryAsync<T>(Command(
            $"SELECT * FROM {source} WHERE {filter} ORDER BY {key}", null, ct))).AsList();
    }
    // SQL text is supplied only by trusted repository implementations; all entity values are parameters.
    protected abstract CommandDefinition Insert(T entity, CancellationToken ct);
    protected abstract CommandDefinition Change(T entity, bool delete, CancellationToken ct);
    protected virtual void CheckAffectedRows(int count) { }
    public async Task<long> AddAsync(T entity, CancellationToken ct = default)
    {
        await EnsureOpenAsync(ct);
        return await TranslateAsync(() => Connection.ExecuteScalarAsync<long>(Insert(entity, ct)));
    }
    public Task UpdateAsync(T entity, CancellationToken ct = default) => MutateAsync(entity, false, ct);
    public Task DeleteAsync(T entity, CancellationToken ct = default) => MutateAsync(entity, true, ct);
    private async Task MutateAsync(T entity, bool delete, CancellationToken ct)
    {
        await EnsureOpenAsync(ct);
        var count = await TranslateAsync(() => Connection.ExecuteAsync(Change(entity, delete, ct)));
        CheckAffectedRows(count);
    }
}

public sealed class GameSnapshotRepository(SqlConnection c, Func<SqlTransaction?> tx)
    : BaseDapperRepository<GameSnapshot>(c, tx, "dbo.GameSnapshots", "GameId", "IsDeleted=0"), IGameSnapshotRepository
{
    private void Validate(GameSnapshot entity)
    {
        if (Transaction is null) throw new InvalidOperationException("Catalog projection writes require a transaction.");
        if (entity.GameId <= 0 || string.IsNullOrWhiteSpace(entity.Name) || entity.Name.Length > 150 ||
            entity.Price <= 0 || entity.Price > 9999999999.99m || decimal.Round(entity.Price, 2) != entity.Price ||
            entity.SourceVersion.Length != 8 || entity.SourceVersion.All(b => b == 0))
            throw new ValidationException("Invalid catalog projection.");
    }
    protected override CommandDefinition Insert(GameSnapshot entity, CancellationToken ct)
    {
        Validate(entity);
        return Command("INSERT dbo.GameSnapshots(GameId,Name,Price,SourceVersion,IsDeleted) VALUES (@GameId,@Name,@Price,@SourceVersion,@IsDeleted); SELECT @GameId;", entity, ct);
    }
    protected override CommandDefinition Change(GameSnapshot entity, bool delete, CancellationToken ct)
    {
        Validate(entity);
        return Command("UPDATE dbo.GameSnapshots SET Name=@Name,Price=@Price,SourceVersion=@SourceVersion,IsDeleted=@IsDeleted WHERE GameId=@GameId AND SourceVersion < @SourceVersion", new { entity.GameId, entity.Name, entity.Price, entity.SourceVersion, IsDeleted = delete }, ct);
    }
    protected override void CheckAffectedRows(int count)
    {
        if (count != 1) throw new BusinessConflictException("Catalog projection missing or source version is stale.");
    }
}
