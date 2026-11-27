using AutoMapper;
using Orders.Domain;
namespace Orders.Bll;

public sealed class OrdersProfile : Profile
{
    public OrdersProfile()
    {
        CreateMap<Customer, CustomerDto>();
        CreateMap<Order, OrderSummaryDto>();
        CreateMap<Order, OrderDto>();
        CreateMap<OrderDetail, OrderDetailDto>();
        CreateMap<OrderItem, OrderItemDto>();
        CreateMap<GameSnapshot, GameSnapshotDto>();
        CreateMap<OrderStatusHistory, OrderStatusHistoryDto>();
    }
}
