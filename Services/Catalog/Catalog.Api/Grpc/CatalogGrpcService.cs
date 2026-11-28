using Platform.Security;
using System.Globalization;
using Google.Protobuf;
using Grpc.Core;
using GameStore.Grpc.Catalog;
using Catalog.Bll;
using Catalog.Domain;
namespace Catalog.Api.Grpc;
[RequirePermission("products:read")]
public sealed class CatalogGrpcService(IGameService service) : CatalogService.CatalogServiceBase
{
    public override async Task<GameReply> GetGame(GetGameRequest request,ServerCallContext context)
    {
        if(request.Id<=0) throw new RpcException(new Status(StatusCode.InvalidArgument,"Id must be positive"));
        try { return ToReply(await service.GetAsync(request.Id,context.CancellationToken)); }
        catch(EntityNotFoundException) { throw new RpcException(new Status(StatusCode.NotFound,"Game not found")); }
        catch(ConflictException) { throw new RpcException(new Status(StatusCode.FailedPrecondition,"Game conflict")); }
        catch(Microsoft.Data.SqlClient.SqlException) { throw new RpcException(new Status(StatusCode.Unavailable,"Catalog database unavailable")); }
    }
    public override async Task<GamesReply> GetGamesByIds(GetGamesByIdsRequest request,ServerCallContext context)
    {
        if(request.Ids.Count==0 || request.Ids.Count>100 || request.Ids.Any(id=>id<=0)) throw new RpcException(new Status(StatusCode.InvalidArgument,"Provide 1–100 positive ids"));
        var result=new GamesReply();
        // EF Core DbContext is scoped, so do not execute its queries concurrently.
        foreach(var id in request.Ids.Distinct())
            try { result.Games.Add(await GetGame(new GetGameRequest { Id=id },context)); }
            catch(RpcException ex) when(ex.StatusCode==StatusCode.NotFound) { result.MissingIds.Add(id); }
        return result;
    }
    public static GameReply ToReply(GameDto dto)=>new() { Id=dto.Id,Name=dto.Name,Sku=dto.Sku,Price=dto.Price.ToString(CultureInfo.InvariantCulture),DeveloperId=dto.DeveloperId,PublisherId=dto.PublisherId,RowVersion=ByteString.CopyFrom(dto.RowVersion) };
}
