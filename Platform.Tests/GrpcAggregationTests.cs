using Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Platform.Aggregator.Clients;
using Platform.Aggregator.DTOs;
using Platform.Aggregator.Services;
using Xunit;
namespace Platform.Tests;
public sealed class GrpcAggregationTests
{
    private static readonly OrderDto Sample=new(1,2,DateTime.UtcNow,"Draft",new byte[8],null,new[]{new OrderItemDto(1,42,"Original",5.01m,2)},Array.Empty<System.Text.Json.JsonElement>());
    private sealed class Orders(Func<Task<OrderDto?>> read):IOrdersClient {public Task<OrderDto?> GetOrderAsync(long id,CancellationToken ct)=>read();}
    private sealed class Catalog(Func<CancellationToken,Task<GameDto?>> read):ICatalogClient {public Task<GameDto?> GetGameAsync(long id,CancellationToken ct)=>read(ct);}
    private sealed class Reviews(Func<CancellationToken,Task<IReadOnlyList<ReviewDto>>> read):IReviewsClient {public Task<IReadOnlyList<ReviewDto>> GetForGameAsync(long id,CancellationToken ct)=>read(ct);}
    [Theory,InlineData(false,false),InlineData(true,false),InlineData(false,true),InlineData(true,true)]
    public async Task GrpcFailuresPreservePartialResponse(bool catalogDown,bool reviewsDown)
    {
        var orders=new Orders(()=>Task.FromResult<OrderDto?>(Sample));
        var catalog=new Catalog(_=>catalogDown?Task.FromException<GameDto?>(new RpcException(new Status(StatusCode.Unavailable,"offline"))):Task.FromResult<GameDto?>(new GameDto(42,"Current","G",99.99m,1,1,new byte[8])));
        var reviews=new Reviews(_=>reviewsDown?Task.FromException<IReadOnlyList<ReviewDto>>(new RpcException(new Status(StatusCode.DeadlineExceeded,"timeout"))):Task.FromResult<IReadOnlyList<ReviewDto>>(Array.Empty<ReviewDto>()));
        var result=await new OrderAggregator(orders,catalog,reviews,NullLogger<OrderAggregator>.Instance).GetFullOrderAsync(1,default);
        Assert.NotNull(result);Assert.Equal(5.01m,result!.Order.Items[0].UnitPrice);Assert.Equal(catalogDown?0:1,result.Games.Count);Assert.Equal((catalogDown?1:0)+(reviewsDown?1:0),result.Warnings.Count);
    }
    [Fact] public async Task OrdersRpcUnavailableBecomes503Exception()
    {
        var orders=new Orders(()=>Task.FromException<OrderDto?>(new RpcException(new Status(StatusCode.Unavailable,"offline"))));
        var catalog=new Catalog(_=>throw new Exception("Must not call"));var reviews=new Reviews(_=>throw new Exception("Must not call"));
        await Assert.ThrowsAsync<OrdersUnavailableException>(()=>new OrderAggregator(orders,catalog,reviews,NullLogger<OrderAggregator>.Instance).GetFullOrderAsync(1,default));
    }
}
