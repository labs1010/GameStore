using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Grpc.Core;
using Platform.Aggregator.Resilience;
using Platform.Aggregator.DTOs;
using O=GameStore.Grpc.Orders;
using C=GameStore.Grpc.Catalog;
using R=GameStore.Grpc.Reviews;
namespace Platform.Aggregator.Clients;
public static class GrpcMapping
{
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    private static DateTime Date(string text)=>DateTime.ParseExact(text,"O",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind);
    private static decimal Money(string text)=>decimal.Parse(text,NumberStyles.Number,CultureInfo.InvariantCulture);
    public static OrderDto Map(O.OrderReply o)=>new(o.Id,o.CustomerId,Date(o.OrderDate),o.Status,o.RowVersion.ToByteArray(),
        o.Details is null ? null : JsonSerializer.SerializeToElement(new { o.Details.OrderId,o.Details.ContactEmail,Comment=o.Details.HasComment?o.Details.Comment:null },Json),
        o.Items.Select(i=>new OrderItemDto(i.OrderId,i.GameId,i.GameName,Money(i.UnitPrice),i.Quantity)).ToArray(),
        o.History.Select(h=>JsonSerializer.SerializeToElement(new { h.Id,h.OrderId,h.OldStatus,h.NewStatus,ChangedAt=Date(h.ChangedAt),h.ChangedBy },Json)).ToArray());
    public static GameDto Map(C.GameReply g)=>new(g.Id,g.Name,g.Sku,Money(g.Price),g.DeveloperId,g.PublisherId,g.RowVersion.ToByteArray());
    private static AuthorDto Map(R.Author a)=>new(a.UserId,a.DisplayName,a.Alias);
    public static ReviewDto Map(R.Review r)=>new(r.Id,r.GameId,r.GameName,Map(r.Author),r.Rating,r.Text,
        r.Comments.Select(c=>JsonSerializer.SerializeToElement(new { Author=Map(c.Author),c.Text,CreatedAt=Date(c.CreatedAt) },Json)).ToArray(),r.CommentsCount,
        r.HasDiscussionId?r.DiscussionId:null,r.HasScreenshotsList?r.Screenshots.ToArray():null,r.HasPlaytimeHours?r.PlaytimeHours:null,r.Version,Date(r.CreatedAt),r.HasUpdatedAt?Date(r.UpdatedAt):null);
}
public static class GrpcCall
{
    private static readonly ActivitySource Source=new("GameStore.GrpcClient");
    public static async Task<T> Run<T>(string service,string method,Func<Task<T>> action,CancellationToken ct)
    {
        using var span=Source.StartActivity($"{service}/{method}",ActivityKind.Client);
        span?.SetTag("rpc.system","grpc");span?.SetTag("rpc.service",service);span?.SetTag("rpc.method",method);
        try { var value=await action();span?.SetTag("rpc.grpc.status_code",0);return value; }
        catch(RpcException ex) { span?.SetTag("rpc.grpc.status_code",(int)ex.StatusCode);span?.SetStatus(ActivityStatusCode.Error);ct.ThrowIfCancellationRequested();throw; }
    }
}
public sealed class GrpcOrdersClient(O.OrdersService.OrdersServiceClient client, GrpcResilience resilience, ServiceTokenProvider? tokens=null) : IOrdersClient
{
    public async Task<OrderDto?> GetOrderAsync(long id,CancellationToken ct)
    {
        var headers=tokens is null?null:await tokens.Metadata("orders-api",ct);
        try { return GrpcMapping.Map(await GrpcCall.Run("gamestore.orders.v1.OrdersService","GetOrder",()=>resilience.Run(ClientPolicy.Orders, token=>client.GetOrderAsync(new O.GetOrderRequest { Id=id },headers:headers,deadline:resilience.Deadline(ClientPolicy.Orders),cancellationToken:token).ResponseAsync,ct),ct)); }
        catch(RpcException ex) when(ex.StatusCode==StatusCode.NotFound) { return null; }
    }
}
public sealed class GrpcCatalogClient(C.CatalogService.CatalogServiceClient client, GrpcResilience resilience, ServiceTokenProvider? tokens=null) : ICatalogClient
{
    public async Task<GameDto?> GetGameAsync(long id,CancellationToken ct)
    {
        var headers=tokens is null?null:await tokens.Metadata("products-api",ct);
        try { return GrpcMapping.Map(await GrpcCall.Run("gamestore.catalog.v1.CatalogService","GetGame",()=>resilience.Run(ClientPolicy.Catalog, token=>client.GetGameAsync(new C.GetGameRequest { Id=id },headers:headers,deadline:resilience.Deadline(ClientPolicy.Catalog),cancellationToken:token).ResponseAsync,ct),ct)); }
        catch(RpcException ex) when(ex.StatusCode==StatusCode.NotFound) { return null; }
    }
}
public sealed class GrpcReviewsClient(R.ReviewsService.ReviewsServiceClient client, GrpcResilience resilience, ServiceTokenProvider? tokens=null) : IReviewsClient
{
    public async Task<IReadOnlyList<ReviewDto>> GetForGameAsync(long id,CancellationToken ct)
    {
        var headers=tokens is null?null:await tokens.Metadata("reviews-api",ct);
        var list=new List<ReviewDto>(); var deadline=resilience.Deadline(ClientPolicy.Reviews);
        for(int page=1;;page++)
        {
            var request=new R.GetForGamesRequest { Page=page,PageSize=100 };request.GameIds.Add(id);
            var response=await GrpcCall.Run("gamestore.reviews.v1.ReviewsService","GetForGames",()=>resilience.Run(ClientPolicy.Reviews,token=>client.GetForGamesAsync(request,headers:headers,deadline:deadline,cancellationToken:token).ResponseAsync,ct),ct);
            if(response.Pages.Count!=1 || response.Pages[0] is not { } result || result.GameId!=id || result.Page!=page || result.PageSize<=0 || result.Total<0) throw new JsonException("Invalid upstream pagination");
            list.AddRange(result.Items.Where(x=>x.GameId==id).Select(GrpcMapping.Map));
            if(result.Items.Count==0 || (long)page*result.PageSize>=result.Total) return list.DistinctBy(x=>x.Id).ToArray();
        }
    }
}
