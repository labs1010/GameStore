using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Orders.Domain;

namespace Orders.Dal;

public sealed class OrderRepository(SqlConnection c, Func<SqlTransaction?> tx)
    : BaseDapperRepository<Order>(c, tx, "dbo.Orders", "Id", "IsDeleted=0"), IOrderRepository
{
    public async Task<Order?> GetWithItemsAsync(long id, CancellationToken ct)
    {
        await EnsureOpenAsync(ct);
        const string sql = """
            SELECT o.*, i.OrderId, i.GameId, i.GameName, i.UnitPrice, i.Quantity
            FROM dbo.Orders o LEFT JOIN dbo.OrderItems i ON i.OrderId=o.Id
            WHERE o.Id=@id AND o.IsDeleted=0 ORDER BY i.GameId
            """;
        Order? result = null;
        await Connection.QueryAsync<Order, OrderItem, Order>(Command(sql, new { id }, ct),
            (order, item) =>
            {
                result ??= order;
                if (item is not null) result.Items.Add(item);
                return result;
            }, splitOn: "OrderId");
        return result;
    }

    private sealed class Header : Order
    {
        public string ContactEmail { get; set; } = "";
        public string? Comment { get; set; }
    }

    public async Task<Order> GetAggregateAsync(long id, CancellationToken ct)
    {
        await EnsureOpenAsync(ct);
        return await TranslateAsync<Order>(async () =>
        {
            using var sets = await Connection.QueryMultipleAsync(Command("dbo.usp_GetOrder",
                new { OrderId = id }, ct, CommandType.StoredProcedure));
            var order = await sets.ReadSingleAsync<Header>();
            order.Details = new OrderDetail { OrderId = id, ContactEmail = order.ContactEmail, Comment = order.Comment };
            order.Items = (await sets.ReadAsync<OrderItem>()).AsList();
            order.History = (await sets.ReadAsync<OrderStatusHistory>()).AsList();
            return order;
        });
    }

    // These overloads preserve the stored-procedure rules, RowVersion and audit actor.
    public Task<long> AddAsync(Order entity, CancellationToken ct = default) =>
        AddAsync(entity.CustomerId, entity.CreatedBy, ct);
    public Task UpdateAsync(Order entity, CancellationToken ct = default) =>
        UpdateAsync(entity.Id, entity.RowVersion,
            (entity.Details ?? throw new ValidationException("Order details are required.")).ContactEmail,
            entity.Details.Comment, entity.UpdatedBy, ct);
    public Task DeleteAsync(Order entity, CancellationToken ct = default) =>
        DeleteAsync(entity.Id, entity.RowVersion, entity.UpdatedBy, ct);

    public async Task<long> AddAsync(long customerId, string actor, CancellationToken ct)
    {
        var args = new DynamicParameters(new { CustomerId = customerId, Actor = actor });
        args.Add("OrderId", dbType: DbType.Int64, direction: ParameterDirection.Output);
        await ExecuteProcedureAsync("dbo.usp_CreateOrder", args, ct);
        return args.Get<long>("OrderId");
    }
    public Task UpdateAsync(long id, byte[] version, string email, string? comment, string actor, CancellationToken ct) =>
        ExecuteProcedureAsync("dbo.usp_UpdateOrder", new { OrderId = id, ExpectedRowVersion = version,
            ContactEmail = email, Comment = comment, Actor = actor }, ct);
    public Task DeleteAsync(long id, byte[] version, string actor, CancellationToken ct) =>
        ExecuteProcedureAsync("dbo.usp_SoftDeleteOrder", new { OrderId = id, ExpectedRowVersion = version, Actor = actor }, ct);
    public Task ChangeStatusAsync(long id, byte[] version, OrderStatus status, string actor, CancellationToken ct) =>
        ExecuteProcedureAsync("dbo.usp_ChangeOrderStatus", new { OrderId = id, ExpectedRowVersion = version,
            NewStatus = status.ToString(), Actor = actor }, ct);
}
public sealed class OrderItemRepository(SqlConnection c, Func<SqlTransaction?> tx)
    : RepositoryBase(c, tx), IOrderItemRepository
{
    public Task AddAsync(long id, byte[] version, long gameId, int quantity, string actor, CancellationToken ct) =>
        ExecuteProcedureAsync("dbo.usp_AddOrderItem", new { OrderId = id, ExpectedRowVersion = version,
            GameId = gameId, Quantity = quantity, Actor = actor }, ct);
}
