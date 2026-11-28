using AutoMapper;
using Platform.EventBus;
using Platform.Caching;
using Orders.Bll.Caching;
using Microsoft.Extensions.Logging;
using Orders.Domain;
using Orders.Dal;

namespace Orders.Bll;

public interface IOrderService
{
    Task<OrderDto> CreateAsync(CreateOrderDto dto, CancellationToken ct);
    Task<OrderDto> GetAsync(long id, CancellationToken ct);
    Task<List<OrderSummaryDto>> AllAsync(CancellationToken ct);
    Task<List<GameSnapshotDto>> GamesAsync(CancellationToken ct);
    Task UpdateAsync(long id, UpdateOrderDto dto, CancellationToken ct);
    Task AddItemAsync(long id, AddOrderItemDto dto, CancellationToken ct);
    Task ChangeStatusAsync(long id, byte[] version, OrderStatus status, CancellationToken ct);
    Task DeleteAsync(long id, VersionDto dto, CancellationToken ct);
}
public sealed class OrderService(IUnitOfWork work, IMapper mapper, ILogger<OrderService> log, TwoLevelCache? cache = null, IEventPublisher? publisher = null) : IOrderService
{
    private const string Actor = "orders-api";
    public async Task<OrderDto> GetAsync(long id, CancellationToken ct) =>
        mapper.Map<OrderDto>(await work.Orders.GetAggregateAsync(id, ct));
    public async Task<List<OrderSummaryDto>> AllAsync(CancellationToken ct) =>
        mapper.Map<List<OrderSummaryDto>>(await work.Orders.GetAllAsync(ct));
    public async Task<List<GameSnapshotDto>> GamesAsync(CancellationToken ct) =>
        cache is null ? await ReadGames(ct) : (await CacheKeys.ReadAsync<List<GameSnapshotDto>>(cache, ReadGames, ct))!;
    private async Task<List<GameSnapshotDto>> ReadGames(CancellationToken ct) => mapper.Map<List<GameSnapshotDto>>(await work.Games.GetAllAsync(ct));

    public async Task<OrderDto> CreateAsync(CreateOrderDto dto, CancellationToken ct)
    {
        if (dto.Items is not { Count: > 0 } || dto.Items.Any(i => i is null || i.Quantity < 1 || i.GameId < 1))
            throw new ValidationException("Замовлення потребує коректних позицій.");
        if (dto.Items.Select(i => i.GameId).Distinct().Count() != dto.Items.Count)
            throw new BusinessConflictException("Гра повторюється.");
        await work.BeginTransactionAsync(ct);
        bool committed = false;
        try
        {
            if (await work.Customers.GetByIdAsync(dto.CustomerId, ct) is null)
                throw new NotFoundException("Покупця не знайдено.");
            long id = await work.Orders.AddAsync(dto.CustomerId, Actor, ct);
            foreach (var item in dto.Items)
            {
                await RequireGameAsync(item.GameId, ct);
                var order = await work.Orders.GetByIdAsync(id, ct) ?? throw new NotFoundException("Замовлення відсутнє.");
                await work.Items.AddAsync(id, order.RowVersion, item.GameId, item.Quantity, Actor, ct);
            }
            var result = await GetAsync(id, ct);
            await work.CommitAsync(ct);
            committed = true;
            if (cache is not null) await CacheKeys.InvalidateAsync(cache, "OrderChanged");
            log.LogInformation("Committed order {OrderId}", id);
            return result;
        }
        catch when (!committed)
        {
            try { await work.RollbackAsync(); log.LogWarning("Rolled back order creation"); }
            catch (Exception cleanup) { log.LogError("Rollback failed ({ErrorType})", cleanup.GetType().Name); }
            throw;
        }
    }
    private async Task RequireGameAsync(long id, CancellationToken ct)
    {
        if (await work.Games.GetByIdAsync(id, ct) is null) throw new NotFoundException("Гру не знайдено.");
    }
    private async Task<Order> CurrentAsync(long id, byte[] version, CancellationToken ct)
    {
        var order = await work.Orders.GetWithItemsAsync(id, ct) ?? throw new NotFoundException("Замовлення не знайдено.");
        if (!order.RowVersion.SequenceEqual(version)) throw new BusinessConflictException("Версія застаріла.");
        return order;
    }
    private async Task<Order> DraftAsync(long id, byte[] version, CancellationToken ct)
    {
        var order = await CurrentAsync(id, version, ct);
        if (order.Status != OrderStatus.Draft) throw new BusinessConflictException("Потрібна чернетка.");
        return order;
    }
    public async Task UpdateAsync(long id, UpdateOrderDto dto, CancellationToken ct)
    {
        await DraftAsync(id, dto.RowVersion, ct);
        await work.Orders.UpdateAsync(id, dto.RowVersion, dto.ContactEmail, dto.Comment, Actor, ct);
        if (cache is not null) await CacheKeys.InvalidateAsync(cache, "OrderChanged");
    }
    public async Task DeleteAsync(long id, VersionDto dto, CancellationToken ct)
    {
        await DraftAsync(id, dto.RowVersion, ct);
        await work.Orders.DeleteAsync(id, dto.RowVersion, Actor, ct);
        if (cache is not null) await CacheKeys.InvalidateAsync(cache, "OrderChanged");
    }
    public async Task AddItemAsync(long id, AddOrderItemDto dto, CancellationToken ct)
    {
        var order = await DraftAsync(id, dto.RowVersion, ct);
        if (dto.Quantity < 1) throw new ValidationException("Кількість має бути додатною.");
        if (order.Items.Any(i => i.GameId == dto.GameId)) throw new BusinessConflictException("Гра вже в замовленні.");
        await RequireGameAsync(dto.GameId, ct);
        await work.Items.AddAsync(id, dto.RowVersion, dto.GameId, dto.Quantity, Actor, ct);
        if (cache is not null) await CacheKeys.InvalidateAsync(cache, "OrderChanged");
    }
    public async Task ChangeStatusAsync(long id, byte[] version, OrderStatus status, CancellationToken ct)
    {
        var order = await CurrentAsync(id, version, ct);
        bool allowed = (order.Status, status) switch
        {
            (OrderStatus.Draft, OrderStatus.Submitted) => order.Items.Count > 0,
            (OrderStatus.Draft or OrderStatus.Submitted, OrderStatus.Cancelled) => true,
            (OrderStatus.Submitted, OrderStatus.Paid) or (OrderStatus.Paid, OrderStatus.Completed) => true,
            _ => false
        };
        if (!allowed) throw new BusinessConflictException("Перехід статусу недоступний.");
        await work.Orders.ChangeStatusAsync(id, version, status, Actor, ct);
        await PostCommit.PublishAsync(publisher, new OrderStatusChangedEvent(id, order.Status.ToString(), status.ToString()), log);
        if (cache is not null) await CacheKeys.InvalidateAsync(cache, "OrderChanged");
    }
}
