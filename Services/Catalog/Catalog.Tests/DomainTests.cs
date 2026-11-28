using AutoMapper;
using Catalog.Bll;
using Catalog.Bll.Specifications;
using Catalog.Dal.Repositories;
using Catalog.Domain;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;
namespace Catalog.Tests;
public class DomainTests
{
    internal static MapperConfiguration Mapping() => new(cfg => cfg.AddProfile<CatalogProfile>(), NullLoggerFactory.Instance);
    private static Game NewGame() => new("Test Game", "TEST-1", 10m, 1, 1);
    [Fact] public void ConstructorAndChanges()
    {
        var game = NewGame(); Assert.Equal("TEST-1", game.Sku); Assert.Equal(10m, game.Price);
        game.Rename("Other"); game.ChangePrice(12.50m); game.ChangeDetails("Description", new DateOnly(2025, 1, 1));
        Assert.Equal("Other", game.Name); Assert.Equal(12.50m, game.Price); Assert.Equal("Description", game.GameDetail!.Description);
    }
    [Theory, InlineData(0), InlineData(-1), InlineData(0.001)] public void RejectsBadPrice(double price)
        => Assert.Throws<DomainException>(() => NewGame().ChangePrice((decimal)price));
    [Fact] public void RejectsBadNameAndSku()
    { Assert.Throws<DomainException>(() => NewGame().Rename(" ")); Assert.Throws<DomainException>(() => new Game("Test", "bad sku", 1, 1, 1)); }
    [Fact] public void GenresAndSoftDelete()
    {
        var game=NewGame(); game.AddGenre(1); game.AddGenre(1); game.AddGenre(2);
        Assert.Equal(2,game.GameGenres.Count); game.RemoveGenre(1); Assert.Single(game.GameGenres);
        game.SoftDelete(); Assert.True(game.IsDeleted); Assert.Throws<DomainException>(() => game.ChangePrice(5));
    }
    [Fact] public async Task Validation()
    {
        var bad = await new CreateGameDtoValidator().ValidateAsync(new() { Name=" ", Sku="bad sku", Price=1.001m, GenreIds=[1,1] });
        Assert.Contains(bad.Errors, x => x.PropertyName=="Sku"); Assert.Contains(bad.Errors, x => x.PropertyName=="GenreIds");
        var filters = await new GameQueryValidator().ValidateAsync(new() { MinPrice=20, MaxPrice=10, SortBy="unknown" });
        Assert.Contains(filters.Errors, x => x.PropertyName=="MaxPrice"); Assert.Contains(filters.Errors, x => x.PropertyName=="SortBy");
    }
    [Fact] public void MapperIsValid()
    { var config=Mapping(); config.AssertConfigurationIsValid(); var dto=config.CreateMapper().Map<GameDto>(NewGame()); Assert.Equal("TEST-1",dto.Sku); }
    [Fact] public async Task DuplicateSkuStopsBeforeWrite()
    {
        var uow=Substitute.For<IUnitOfWork>(); var games=Substitute.For<IGameRepository>(); uow.Games.Returns(games);
        games.ExistsBySkuAsync("TEST-1",Arg.Any<CancellationToken>()).Returns(true);
        var service=new GameService(uow, Mapping().CreateMapper());
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(new() { Sku="TEST-1" },default));
        await uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
    [Fact] public void SpecificationsHaveCriteriaAndPagination()
    {
        var spec=new GamesFilterSpec(new() { Search="Test", MinPrice=5, Page=2, PageSize=5 });
        Assert.Equal(5,spec.Skip); Assert.Equal(5,spec.Take); Assert.Equal(2,spec.WhereExpressions.Count());
        var second=new GamesByGenreSpec(1,1,5); Assert.Single(second.WhereExpressions); Assert.Equal(5,second.Take);
    }
}
