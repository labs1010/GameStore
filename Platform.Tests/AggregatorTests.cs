using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Platform.Aggregator.Clients;
using Platform.Aggregator.Services;
using Xunit;
namespace Platform.Tests;
public sealed class AggregatorTests
{
    private const string Order = """{"id":1,"customerId":2,"orderDate":"2026-01-01T00:00:00Z","status":"Draft","rowVersion":"AAAAAAAAAAA=","items":[{"orderId":1,"gameId":42,"gameName":"Original","unitPrice":5,"quantity":2},{"orderId":1,"gameId":42,"gameName":"Original","unitPrice":5,"quantity":1}],"history":[]}""";
    private const string Game = """{"id":42,"name":"Current","sku":"G-42","price":12,"developerId":1,"publisherId":1,"rowVersion":"AAAAAAAAAAA="}""";
    private const string Reviews = """{"items":[{"id":"abc","gameId":42,"gameName":"Current","author":{"userId":"u","displayName":"U","alias":"U"},"rating":5,"text":"Good","comments":[],"commentsCount":0,"version":1,"createdAt":"2026-01-01T00:00:00Z"},{"id":"other","gameId":99}],"total":2,"page":1,"pageSize":100}""";
    private static HttpResponseMessage Json(string s) => new(HttpStatusCode.OK) { Content = new StringContent(s, Encoding.UTF8, "application/json") };
    private static HttpResponseMessage Status(HttpStatusCode status) => new(status);
    private static HttpClient Client(Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> send) => new(new Stub(send)) { BaseAddress = new Uri("http://test") };
    private static Task<HttpResponseMessage> Reply(string s) => Task.FromResult(Json(s));
    private static OrderAggregator Create(HttpClient o, HttpClient c, HttpClient r) => new(new OrdersClient(o, NullLogger<OrdersClient>.Instance), new CatalogClient(c, NullLogger<CatalogClient>.Instance), new ReviewsClient(r, NullLogger<ReviewsClient>.Instance), NullLogger<OrderAggregator>.Instance);
    [Theory]
    [InlineData(false,false)] [InlineData(true,false)] [InlineData(false,true)] [InlineData(true,true)]
    public async Task FullOrPartial(bool catalogFails, bool reviewsFail)
    {
        int catalogCalls = 0, reviewCalls = 0;
        using var o = Client((_,_) => Reply(Order));
        using var c = Client((req,_) => { Assert.Equal("/api/games/42", req.RequestUri!.AbsolutePath); Interlocked.Increment(ref catalogCalls); return catalogFails ? Task.FromResult(Status(HttpStatusCode.ServiceUnavailable)) : Reply(Game); });
        using var r = Client((req,_) => { Assert.Contains("gameId=42", req.RequestUri!.Query); Interlocked.Increment(ref reviewCalls); return reviewsFail ? Task.FromException<HttpResponseMessage>(new HttpRequestException("offline")) : Reply(Reviews); });
        var result = Assert.IsType<Platform.Aggregator.DTOs.FullOrderDto>(await Create(o,c,r).GetFullOrderAsync(1,default));
        Assert.Equal(1,catalogCalls); Assert.Equal(1,reviewCalls);
        Assert.Equal(catalogFails ? 0 : 1,result.Games.Count); Assert.Equal(reviewsFail ? 0 : 1,result.Reviews.Count);
        Assert.Equal((catalogFails?1:0)+(reviewsFail?1:0),result.Warnings.Count);
        Assert.Equal(5m,result.Order.Items[0].UnitPrice); Assert.Equal("Draft",result.Order.Status);
        if (!catalogFails) Assert.Equal(12m,result.Games[0].Price);
        if (!reviewsFail) Assert.Equal("abc",result.Reviews[0].Id);
    }
    [Fact] public async Task OrdersNotFound()
    {
        using var o = Client((_,_) => Task.FromResult(Status(HttpStatusCode.NotFound)));
        using var c = Client((_,_) => throw new InvalidOperationException("Must not call"));
        Assert.Null(await Create(o,c,c).GetFullOrderAsync(1,default));
    }
    [Fact] public async Task OrdersOffline()
    {
        using var o = Client((_,_) => Task.FromResult(Status(HttpStatusCode.ServiceUnavailable)));
        using var c = Client((_,_) => throw new InvalidOperationException("Must not call"));
        await Assert.ThrowsAsync<OrdersUnavailableException>(() => Create(o,c,c).GetFullOrderAsync(1,default));
    }
    [Fact] public async Task CallsOverlapUsingBarrier()
    {
        var catalogStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reviewsStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var o = Client((_,_) => Reply(Order));
        using var c = Client(async (_,ct) => { catalogStarted.SetResult(); await reviewsStarted.Task.WaitAsync(ct); return Json(Game); });
        using var r = Client(async (_,ct) => { reviewsStarted.SetResult(); await catalogStarted.Task.WaitAsync(ct); return Json(Reviews); });
        var result = await Create(o,c,r).GetFullOrderAsync(1,timeout.Token);
        Assert.Empty(result!.Warnings);
    }
    [Fact] public async Task TimeoutBecomesWarning()
    {
        using var o = Client((_,_) => Reply(Order));
        using var c = Client((_,_) => Task.FromException<HttpResponseMessage>(new Polly.Timeout.TimeoutRejectedException()));
        using var r = Client((_,_) => Reply(Reviews));
        Assert.Single((await Create(o,c,r).GetFullOrderAsync(1,default))!.Warnings);
    }
    [Fact] public async Task ClientCancellationPropagates()
    {
        using var token = new CancellationTokenSource();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var o = Client((_,_) => Reply(Order));
        using var c = Client(async (_,ct) => { started.SetResult(); await Task.Delay(Timeout.Infinite,ct); return Json(Game); });
        using var r = Client((_,_) => Reply(Reviews));
        var task = Create(o,c,r).GetFullOrderAsync(1,token.Token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5)); token.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }
    [Fact] public async Task UnexpectedBugNotHidden()
    {
        using var o = Client((_,_) => Reply(Order)); using var c = Client((_,_) => throw new InvalidOperationException()); using var r = Client((_,_) => Reply(Reviews));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(o,c,r).GetFullOrderAsync(1,default));
    }
    private sealed class Stub(Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> send) : HttpMessageHandler
    { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request,cancellationToken); }
}
