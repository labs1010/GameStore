using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Orders.Bll;
using Orders.Dal;
using Orders.Domain;
using Xunit;

namespace Orders.Tests;

public class ServiceTests
{
    private readonly IUnitOfWork work = Substitute.For<IUnitOfWork>();
    private readonly OrderService service;
    private readonly IMapper mapper;
    private static readonly CancellationToken Ct = default;
    private readonly Order order = new() { Id = 42, CustomerId = 2, RowVersion = new byte[8] };
    public ServiceTests()
    {
        var services = new ServiceCollection();
        services.AddLogging().AddAutoMapper(_ => { }, typeof(OrdersProfile));
        mapper = services.BuildServiceProvider().GetRequiredService<IMapper>();
        service = new(work, mapper, NullLogger<OrderService>.Instance);
        work.Customers.GetByIdAsync(2, Ct).Returns(new Customer { Id = 2 });
        work.Games.GetByIdAsync(1, Ct).Returns(new GameSnapshot { GameId = 1, Price = 99 });
        work.Orders.AddAsync(2, "orders-api", Ct).Returns(42L);
        work.Orders.GetByIdAsync(42, Ct).Returns(order);
        work.Orders.GetWithItemsAsync(42, Ct).Returns(order);
        work.Orders.GetAggregateAsync(42, Ct).Returns(order);
    }
    private static CreateOrderDto Request(params long[] games) => new()
    {
        CustomerId = 2, Items = games.Select(id => new CreateOrderItemDto { GameId = id, Quantity = 1 }).ToList()
    };

    [Fact] public void MappingConfigurationIsValid() => mapper.ConfigurationProvider.AssertConfigurationIsValid();

    [Fact] public async Task SuccessCommitsAndReturnsHistoricalPrice()
    {
        order.Items.Add(new() { GameId = 1, UnitPrice = 5 });
        var result = await service.CreateAsync(Request(1), Ct);
        Assert.Equal(5m, Assert.Single(result.Items).UnitPrice);
        await work.Received(1).CommitAsync(Ct);
        await work.DidNotReceive().RollbackAsync();
    }
    [Fact] public async Task MissingCustomerRollsBack()
    {
        var dto = Request(1);
        dto.CustomerId = 77;
        work.Customers.GetByIdAsync(77, Ct).Returns((Customer?)null);
        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(dto, Ct));
        await work.Received().RollbackAsync();
    }
    [Fact] public async Task MissingSecondGameRollsBackAfterFirstWrite()
    {
        work.Games.GetByIdAsync(999, Ct).Returns((GameSnapshot?)null);
        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(Request(1,999), Ct));
        Received.InOrder(() => {
            work.Items.AddAsync(42, order.RowVersion, 1, 1, "orders-api", Ct);
            work.RollbackAsync();
        });
        await work.DidNotReceive().CommitAsync(Ct);
    }
    [Fact] public async Task RejectsEmptyOrder() =>
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(Request(), Ct));
    [Fact] public async Task RejectsZeroQuantity()
    {
        var dto = Request(1);
        dto.Items[0].Quantity = 0;
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(dto, Ct));
    }
    [Fact] public async Task RejectsDuplicateGame() =>
        await Assert.ThrowsAsync<BusinessConflictException>(() => service.CreateAsync(Request(1,1), Ct));
    [Fact] public async Task ConfirmRequiresExistingOrder()
    {
        work.Orders.GetWithItemsAsync(88, Ct).Returns((Order?)null);
        await Assert.ThrowsAsync<NotFoundException>(() => service.ChangeStatusAsync(88, order.RowVersion, OrderStatus.Submitted, Ct));
    }
    [Fact] public async Task ConfirmsNonemptyDraft()
    {
        order.Items.Add(new() { GameId = 1 });
        await service.ChangeStatusAsync(42, order.RowVersion, OrderStatus.Submitted, Ct);
        await work.Orders.Received().ChangeStatusAsync(42, order.RowVersion, OrderStatus.Submitted, "orders-api", Ct);
    }
    [Theory]
    [InlineData(OrderStatus.Submitted, OrderStatus.Submitted)]
    [InlineData(OrderStatus.Completed, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Draft, OrderStatus.Paid)]
    [InlineData(OrderStatus.Draft, OrderStatus.Submitted)]
    public async Task InvalidTransitionConflicts(OrderStatus from, OrderStatus to)
    {
        order.Status = from;
        await Assert.ThrowsAsync<BusinessConflictException>(() => service.ChangeStatusAsync(42, order.RowVersion, to, Ct));
    }
}
