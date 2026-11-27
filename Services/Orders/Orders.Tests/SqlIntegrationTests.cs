using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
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
    [SqlFact]
    public async Task HttpRequestsPersistAndRollbackInTheDedicatedDatabase()
    {
        var connection = TestConnection();
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:OrdersDb"] = connection })));
        using var client = factory.CreateClient();
        Assert.Equal(connection, factory.Services.GetRequiredService<IConfiguration>().GetConnectionString("OrdersDb"));

        var buyer = new { fullName = "O'Brien", email = $"{Guid.NewGuid():N}@example.test" };
        using var created = await client.PostAsJsonAsync("/api/customers", buyer);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var customer = await client.GetFromJsonAsync<CustomerDto>(created.Headers.Location);
        Assert.Equal(buyer.fullName, customer!.FullName);
        using var duplicate = await client.PostAsJsonAsync("/api/customers", buyer);
        await AssertProblemAsync(duplicate, HttpStatusCode.Conflict);

        var first = new { gameId = 1L, quantity = 1 };
        var unknown = new { gameId = long.MaxValue, quantity = 1 };
        using var failed = await client.PostAsJsonAsync("/api/orders",
            new { customerId = customer.Id, items = new[] { first, unknown } });
        await AssertProblemAsync(failed, HttpStatusCode.NotFound);
        await using var observer = new SqlConnection(connection);
        Assert.Equal(0, await observer.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Orders WHERE CustomerId=@Id", new { customer.Id }));

        using var success = await client.PostAsJsonAsync("/api/orders",
            new { customerId = customer.Id, items = new[] { first } });
        Assert.Equal(HttpStatusCode.Created, success.StatusCode);
        var order = await client.GetFromJsonAsync<JsonElement>(success.Headers.Location);
        Assert.Equal(1, order.GetProperty("items").GetArrayLength());
        var path = $"/api/orders/{order.GetProperty("id").GetInt64()}";
        var version = new { rowVersion = order.GetProperty("rowVersion").GetString() };
        using var submit = await client.PostAsJsonAsync(path + "/confirm", version);
        Assert.Equal(HttpStatusCode.NoContent, submit.StatusCode);
        using var stale = await client.PostAsJsonAsync(path + "/confirm", version);
        await AssertProblemAsync(stale, HttpStatusCode.Conflict);
        var submitted = await client.GetFromJsonAsync<JsonElement>(path);
        using var repeated = await client.PostAsJsonAsync(path + "/confirm",
            new { rowVersion = submitted.GetProperty("rowVersion").GetString() });
        await AssertProblemAsync(repeated, HttpStatusCode.Conflict);
        var history = await client.GetFromJsonAsync<JsonElement>(path + "/history");
        Assert.Equal("Submitted", Assert.Single(history.EnumerateArray()).GetProperty("newStatus").GetString());
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));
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
