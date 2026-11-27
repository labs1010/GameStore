using System.Data;
using Microsoft.Data.SqlClient;
using Orders.Domain;

namespace Orders.Dal;

public sealed class CustomerRepository(SqlConnection c, Func<SqlTransaction?> tx)
    : RepositoryBase(c, tx), ICustomerRepository
{
    private const string Columns = "Id,FullName,Email,CreatedAt,CreatedBy,UpdatedAt,UpdatedBy,IsDeleted,RowVersion";
    private static SqlParameter Text(string name, string value, int length) =>
        new(name, SqlDbType.NVarChar, length) { Value = value };
    private static SqlParameter Id(long value) => new("@id", SqlDbType.BigInt) { Value = value };

    private async Task<List<Customer>> ReadAsync(string where, SqlParameter? parameter, CancellationToken ct)
    {
        await EnsureOpenAsync(ct);
        await using var cmd = new SqlCommand($"SELECT {Columns} FROM dbo.Customers WHERE {where} ORDER BY Id", Connection, Transaction);
        if (parameter is not null) cmd.Parameters.Add(parameter);
        await using SqlDataReader reader = await cmd.ExecuteReaderAsync(ct);
        var rows = new List<Customer>();
        while (await reader.ReadAsync(ct))
            rows.Add(new Customer { Id = reader.GetInt64(0), FullName = reader.GetString(1), Email = reader.GetString(2),
                CreatedAt = reader.GetDateTime(3), CreatedBy = reader.GetString(4), UpdatedAt = reader.GetDateTime(5),
                UpdatedBy = reader.GetString(6), IsDeleted = reader.GetBoolean(7), RowVersion = reader.GetFieldValue<byte[]>(8) });
        return rows;
    }
    public async Task<Customer?> GetByIdAsync(long id, CancellationToken ct) =>
        (await ReadAsync("IsDeleted=0 AND Id=@id", Id(id), ct)).SingleOrDefault();
    public async Task<Customer?> FindByEmailAsync(string email, CancellationToken ct) =>
        (await ReadAsync("Email=@email", Text("@email", email, 254), ct)).SingleOrDefault();
    public async Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken ct) =>
        await ReadAsync("IsDeleted=0", null, ct);

    public async Task<long> AddAsync(string name, string email, CancellationToken ct)
    {
        await EnsureOpenAsync(ct);
        const string sql = "INSERT dbo.Customers(FullName,Email) OUTPUT inserted.Id VALUES (@name,@email)";
        await using var cmd = new SqlCommand(sql, Connection, Transaction);
        cmd.Parameters.Add(Text("@name", name, 150));
        cmd.Parameters.Add(Text("@email", email, 254));
        return Convert.ToInt64(await TranslateAsync(() => cmd.ExecuteScalarAsync(ct)));
    }

    public async Task<bool> ChangeAsync(long id, byte[] version, string name, string email, bool delete, CancellationToken ct)
    {
        await EnsureOpenAsync(ct);
        const string sql = """
            UPDATE dbo.Customers SET FullName=@name, Email=@email, IsDeleted=@deleted,
                UpdatedAt=SYSUTCDATETIME(), UpdatedBy=SUSER_SNAME()
            WHERE Id=@id AND RowVersion=@version AND IsDeleted=0
            """;
        await using var cmd = new SqlCommand(sql, Connection, Transaction);
        cmd.Parameters.Add(Id(id));
        cmd.Parameters.Add(Text("@name", name, 150));
        cmd.Parameters.Add(Text("@email", email, 254));
        cmd.Parameters.Add("@version", SqlDbType.Binary, 8).Value = version;
        cmd.Parameters.Add("@deleted", SqlDbType.Bit).Value = delete;
        return await TranslateAsync(() => cmd.ExecuteNonQueryAsync(ct)) == 1;
    }
}
