using AutoMapper;
using Orders.Bll;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Dapper;
using Microsoft.Data.SqlClient;
using Orders.Dal;
using Orders.Domain;
using Xunit;

namespace Orders.Tests;

public sealed class SqlFactAttribute : FactAttribute
{
    public SqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GAMESTORE_TEST_SQL")))
            Skip = "Run scripts/Test-Sql.ps1 to supply the separate test database.";
    }
}
public class SqlIntegrationTests
{
    private static readonly CancellationToken Ct = default;
    private static string TestConnection()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("GAMESTORE_TEST_SQL"));
        if (cs.InitialCatalog != "GameStoreOrders_Lab02Test" || cs.UserID != "gs_orders")
            throw new InvalidOperationException("Dedicated test database and limited login required.");
        return cs.ConnectionString;
    }
    [SqlFact] public async Task ProcedureFailureRollsBackAlreadyInsertedRows()
    {
        var cs = TestConnection();
        await using var work = new UnitOfWork(cs);
        await work.BeginTransactionAsync(Ct);
        string email = $"{Guid.NewGuid():N}@example.test";
        long customer = await work.Customers.AddAsync("O'Brien", email, Ct);
        Assert.Equal("O'Brien", (await work.Customers.GetByIdAsync(customer, Ct))!.FullName);
        long id = await work.Orders.AddAsync(customer, "qa", Ct);
        var empty = await work.Orders.GetWithItemsAsync(id, Ct);
        Assert.Empty(empty!.Items);
        await work.Items.AddAsync(id, empty.RowVersion, 1, 2, "qa", Ct);
        var inside = await work.Orders.GetAggregateAsync(id, Ct);
        Assert.NotNull(inside.Details);
        Assert.Single(inside.Items);
        await Assert.ThrowsAsync<NotFoundException>(() => work.Items.AddAsync(id, inside.RowVersion, long.MaxValue, 1, "qa", Ct));
        await work.RollbackAsync();
        await using var check = new SqlConnection(cs);
        Assert.Equal(0, await check.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Orders WHERE Id=@id", new { id }));
        Assert.Equal(0, await check.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.OrderItems WHERE OrderId=@id", new { id }));
        Assert.Null(await work.Customers.FindByEmailAsync(email, Ct));
        // The FK also prevents a surviving OrderDetail without its parent.
    }
    [SqlFact] public async Task CommittedOrderIsVisibleToAnotherConnection()
    {
        var cs = TestConnection();
        await using var work = new UnitOfWork(cs);
        await work.BeginTransactionAsync(Ct);
        long id = await work.Orders.AddAsync(1, "qa", Ct);
        var empty = await work.Orders.GetByIdAsync(id, Ct);
        await work.Items.AddAsync(id, empty!.RowVersion, 1, 1, "qa", Ct);
        await work.CommitAsync(Ct);
        await using var other = new UnitOfWork(cs);
        var joined = await other.Orders.GetWithItemsAsync(id, Ct);
        var item = Assert.Single(joined!.Items);
        Assert.Equal((await other.Games.GetByIdAsync(1, Ct))!.Price, item.UnitPrice);
        await Assert.ThrowsAsync<BusinessConflictException>(() =>
            other.Orders.ChangeStatusAsync(id, empty.RowVersion, OrderStatus.Submitted, "qa", Ct));
        await other.Orders.ChangeStatusAsync(id, joined.RowVersion, OrderStatus.Submitted, "qa", Ct);
        var result = await other.Orders.GetAggregateAsync(id, Ct);
        Assert.Equal(OrderStatus.Submitted, Assert.Single(result.History).NewStatus);
        await using var conn = new SqlConnection(cs);
        Assert.Equal("gs_orders", await conn.ExecuteScalarAsync<string>("SELECT SUSER_SNAME()"));
        Assert.Equal(0, await conn.ExecuteScalarAsync<int>("SELECT HAS_PERMS_BY_NAME('dbo.Orders','OBJECT','UPDATE')"));
    }
    [SqlFact] public async Task ServiceRollsBackAfterFirstValidGame()
    {
        string cs = TestConnection();
        await using var work = new UnitOfWork(cs);
        long customer = await work.Customers.AddAsync("O'Brien", $"{Guid.NewGuid():N}@example.test", Ct);
        var registrations = new ServiceCollection();
        registrations.AddLogging().AddAutoMapper(_ => { }, typeof(OrdersProfile));
        using var services = registrations.BuildServiceProvider();
        var service = new OrderService(work, services.GetRequiredService<IMapper>(), NullLogger<OrderService>.Instance);
        var dto = new CreateOrderDto {
            CustomerId = customer,
            Items = [new() { GameId = 1, Quantity = 1 }, new() { GameId = long.MaxValue, Quantity = 1 }]
        };
        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(dto, Ct));
        await using var observer = new SqlConnection(cs);
        Assert.Equal(0, await observer.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Orders WHERE CustomerId=@customer", new { customer }));
    }

    [SqlFact] public async Task UniqueEmailBecomesConflict()
    {
        await using var work = new UnitOfWork(TestConnection());
        await work.BeginTransactionAsync(Ct);
        string email = $"{Guid.NewGuid():N}@example.test";
        await work.Customers.AddAsync("O'Brien", email, Ct);
        await Assert.ThrowsAsync<BusinessConflictException>(() => work.Customers.AddAsync("Another", email, Ct));
        await work.RollbackAsync();
    }
}
