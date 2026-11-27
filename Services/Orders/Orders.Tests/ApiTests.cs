using Microsoft.AspNetCore.Hosting;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Orders.Bll;
using Orders.Domain;
using Xunit;

namespace Orders.Tests;

public class ApiTests : IDisposable
{
    private readonly IOrderService orders = Substitute.For<IOrderService>();
    private readonly ICustomerService customers = Substitute.For<ICustomerService>();
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;
    public ApiTests()
    {
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.ConfigureServices(s => { s.AddScoped(_ => orders); s.AddScoped(_ => customers); }));
        client = factory.CreateClient();
    }
    public void Dispose() { client.Dispose(); factory.Dispose(); }
    [Fact] public async Task GetReturnsData()
    {
        orders.GetAsync(7, Arg.Any<CancellationToken>()).Returns(new OrderDto { Id = 7 });
        var response = await client.GetAsync("/api/orders/7");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(7L, (await response.Content.ReadFromJsonAsync<OrderDto>())!.Id);
    }
    [Theory]
    [InlineData("customers")]
    [InlineData("orders")]
    public async Task CreatedHasLocation(string resource)
    {
        orders.CreateAsync(Arg.Any<CreateOrderDto>(), Arg.Any<CancellationToken>()).Returns(new OrderDto { Id = 7 });
        customers.CreateAsync(Arg.Any<CreateCustomerDto>(), Arg.Any<CancellationToken>()).Returns(new CustomerDto { Id = 7 });
        object body = resource == "orders" ? new { customerId = 1, items = new[] { new { gameId = 1, quantity = 1 } } }
            : new { fullName = "O'Brien", email = "test@example.test" };
        var response = await client.PostAsJsonAsync("/api/" + resource, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/api/" + resource + "/7", response.Headers.Location!.ToString());
        Assert.Equal(7L, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64());
    }
    [Fact] public async Task InvalidBodyStopsBeforeService()
    {
        var response = await client.PostAsJsonAsync("/api/orders", new { customerId = 0, items = Array.Empty<object>() });
        await ProblemAsync(response, 400);
        await orders.DidNotReceive().CreateAsync(Arg.Any<CreateOrderDto>(), Arg.Any<CancellationToken>());
    }
    [Theory]
    [InlineData("missing",404)]
    [InlineData("stale",409)]
    [InlineData("unexpected",500)]
    public async Task MapsServiceError(string reason, int status)
    {
        Exception ex = reason switch { "missing" => new NotFoundException("Missing"),
            "stale" => new BusinessConflictException("Stale"), _ => new InvalidOperationException("PRIVATE INFO") };
        orders.ChangeStatusAsync(7, Arg.Any<byte[]>(), OrderStatus.Submitted, Arg.Any<CancellationToken>()).ThrowsAsync(ex);
        var response = await client.PostAsJsonAsync("/api/orders/7/confirm", new { rowVersion = new byte[8] });
        await ProblemAsync(response, status);
        Assert.DoesNotContain("PRIVATE INFO", await response.Content.ReadAsStringAsync());
    }
    private static async Task ProblemAsync(HttpResponseMessage response, int status)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var doc = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(status, doc.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(doc.GetProperty("traceId").GetString()));
    }
    [Fact] public async Task ConfirmReturnsEmpty204()
    {
        var response = await client.PostAsJsonAsync("/api/orders/7/confirm", new { rowVersion = new byte[8] });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
    }
    [Fact] public async Task SwaggerListsApi()
    {
        var spec = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        Assert.True(spec.GetProperty("paths").TryGetProperty("/api/orders/{id}/confirm", out _));
    }
}
