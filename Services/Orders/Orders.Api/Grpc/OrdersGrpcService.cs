using Platform.Security;
using System.Globalization;
using Google.Protobuf;
using Grpc.Core;
using GameStore.Grpc.Orders;
using Orders.Bll;
using Orders.Domain;
namespace Orders.Api.Grpc;
[RequirePermission("orders:read")]
public sealed class OrdersGrpcService(IOrderService service, IConfiguration configuration) : OrdersService.OrdersServiceBase
{
    public override async Task<OrderReply> GetOrder(GetOrderRequest request,ServerCallContext context)
    {
        if(request.Id<=0) throw new RpcException(new Status(StatusCode.InvalidArgument,"Id must be positive"));
        try { var row=await service.GetAsync(request.Id,context.CancellationToken); if(!Security.Owns(context.GetHttpContext().User,configuration,row.CustomerId,true)) throw new RpcException(new Status(StatusCode.PermissionDenied,"Order access denied")); return ToReply(row); }
        catch(NotFoundException) { throw new RpcException(new Status(StatusCode.NotFound,"Order not found")); }
        catch(ValidationException) { throw new RpcException(new Status(StatusCode.InvalidArgument,"Invalid order request")); }
        catch(BusinessConflictException) { throw new RpcException(new Status(StatusCode.FailedPrecondition,"Order conflict")); }
        catch(Microsoft.Data.SqlClient.SqlException) { throw new RpcException(new Status(StatusCode.Unavailable,"Orders database unavailable")); }
    }
    public static OrderReply ToReply(OrderDto dto)
    {
        var result=new OrderReply { Id=dto.Id, CustomerId=dto.CustomerId, OrderDate=dto.OrderDate.ToString("O",CultureInfo.InvariantCulture), Status=dto.Status.ToString(), RowVersion=ByteString.CopyFrom(dto.RowVersion) };
        if(dto.Details is {} d) { result.Details=new OrderDetails { OrderId=d.OrderId, ContactEmail=d.ContactEmail }; if(d.Comment is not null) result.Details.Comment=d.Comment; }
        result.Items.AddRange(dto.Items.Select(i=>new GameStore.Grpc.Orders.OrderItem { OrderId=i.OrderId,GameId=i.GameId,GameName=i.GameName,UnitPrice=i.UnitPrice.ToString(CultureInfo.InvariantCulture),Quantity=i.Quantity }));
        result.History.AddRange(dto.History.Select(h=>new OrderHistory { Id=h.Id,OrderId=h.OrderId,OldStatus=h.OldStatus.ToString(),NewStatus=h.NewStatus.ToString(),ChangedAt=h.ChangedAt.ToString("O",CultureInfo.InvariantCulture),ChangedBy=h.ChangedBy }));
        return result;
    }
}
