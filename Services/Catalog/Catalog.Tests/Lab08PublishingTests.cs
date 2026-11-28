using Catalog.Bll;
using Catalog.Dal.Repositories;
using Catalog.Domain;
using NSubstitute;
using Platform.EventBus;
using Xunit;
namespace Catalog.Tests;
public sealed class Lab08PublishingTests
{
    private sealed class Publisher : IEventPublisher
    {
        public List<IntegrationEvent> Events { get; } = new();
        public bool Committed { get; set; }
        public bool PublishedBeforeCommit { get; private set; }
        public Task PublishAsync(IntegrationEvent e, CancellationToken ct)
        { PublishedBeforeCommit |= !Committed; Events.Add(e); return Task.CompletedTask; }
    }
    [Theory,InlineData(false),InlineData(true)]
    public async Task PriceEventOnlyAfterCommit(bool fail)
    {
        var game = new Game("Game","TEST-1",10,1,1);
        var work = Substitute.For<IUnitOfWork>(); var games=Substitute.For<IGameRepository>(); work.Games.Returns(games);
        games.GetWithDetailsAsync(1,Arg.Any<CancellationToken>(),true).Returns(game);
        var publisher = new Publisher();
        work.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(_ => { if(fail) throw new ConflictException("rollback"); publisher.Committed=true; return Task.FromResult(1); });
        var service = new GameService(work,DomainTests.Mapping().CreateMapper(),publisher:publisher);
        var task = service.ChangePriceAsync(1,new ChangePriceDto{Price=12,RowVersion=game.RowVersion},default);
        if(fail) { await Assert.ThrowsAsync<ConflictException>(()=>task); Assert.Empty(publisher.Events); }
        else { await task; var e=Assert.IsType<GamePriceChangedEvent>(Assert.Single(publisher.Events)); Assert.Equal(10m,e.OldPrice); Assert.Equal(12m,e.Price); Assert.False(publisher.PublishedBeforeCommit); }
    }
}
