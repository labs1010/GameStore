using Ardalis.Specification;
using Platform.EventBus;
using Microsoft.Extensions.Logging;
using Platform.Caching;
using Catalog.Bll.Caching;
using AutoMapper;
using Catalog.Bll.Specifications;
using Catalog.Dal.Repositories;
using Catalog.Domain;
namespace Catalog.Bll;
public interface IGameService
{
    Task<GameDto> GetAsync(long id, CancellationToken ct);
    Task<GameDetailsDto> DetailsAsync(long id, CancellationToken ct);
    Task<PagedResult<GameDto>> ListAsync(GameQuery query, CancellationToken ct);
    Task<PagedResult<GameDto>> ByGenreAsync(long id, int page, int pageSize, CancellationToken ct);
    Task<GameDto> CreateAsync(CreateGameDto input, CancellationToken ct);
    Task<GameDto> UpdateAsync(long id, UpdateGameDto input, CancellationToken ct);
    Task<GameDto> ChangePriceAsync(long id, ChangePriceDto input, CancellationToken ct);
    Task<GameDto> PublishAsync(long id, CancellationToken ct);
    Task DeleteAsync(long id, CancellationToken ct);
    Task<IReadOnlyList<GameDto>> RecentlyAddedAsync(long genreId, DateTime since, CancellationToken ct);
}
public sealed class GameService(IUnitOfWork unitOfWork, IMapper mapper, TwoLevelCache? cache = null, IEventPublisher? publisher = null, ILogger<GameService>? logger = null) : IGameService
{
    private async Task<Game> Load(long id, CancellationToken ct, bool tracking = false)
        => await unitOfWork.Games.GetWithDetailsAsync(id, ct, tracking) ?? throw new EntityNotFoundException("Game not found.");
    public async Task<GameDto> GetAsync(long id, CancellationToken ct)
        => cache is null ? await ReadGame(id,ct) : (await CacheKeys.ReadAsync<GameDto>(cache, CacheKeys.Game(id), token => ReadGame(id,token), ct))!;
    private async Task<GameDto> ReadGame(long id,CancellationToken ct) => mapper.Map<GameDto>(await Load(id, ct));
    public async Task<GameDetailsDto> DetailsAsync(long id, CancellationToken ct) => mapper.Map<GameDetailsDto>(await Load(id, ct));
    private async Task<PagedResult<GameDto>> PageAsync(ISpecification<Game> spec, int page, int size, CancellationToken ct)
    {
        var total = await unitOfWork.Games.CountAsync(spec, ct);
        var games = await unitOfWork.Games.ListAsync(spec, ct);
        return new(mapper.Map<List<GameDto>>(games), total, page, size);
    }
    public Task<PagedResult<GameDto>> ListAsync(GameQuery query, CancellationToken ct) => PageAsync(new GamesFilterSpec(query), query.Page, query.PageSize, ct);
    public Task<PagedResult<GameDto>> ByGenreAsync(long id, int page, int pageSize, CancellationToken ct) => PageAsync(new GamesByGenreSpec(id, page, pageSize), page, pageSize, ct);
    private async Task CheckReferences(long developerId, long publisherId, long[] genreIds, CancellationToken ct)
    {
        if (await unitOfWork.Developers.GetByIdAsync(developerId, ct) is not { IsDeleted: false }) throw new EntityNotFoundException("Developer not found.");
        if (await unitOfWork.Publishers.GetByIdAsync(publisherId, ct) is not { IsDeleted: false }) throw new EntityNotFoundException("Publisher not found.");
        foreach (var id in genreIds)
            if (await unitOfWork.Genres.GetByIdAsync(id, ct) is not { IsDeleted: false }) throw new EntityNotFoundException($"Genre {id} not found.");
    }
    public async Task<GameDto> CreateAsync(CreateGameDto input, CancellationToken ct)
    {
        if (await unitOfWork.Games.ExistsBySkuAsync(input.Sku, ct)) throw new ConflictException("SKU already exists.");
        await CheckReferences(input.DeveloperId, input.PublisherId, input.GenreIds, ct);
        var game = new Game(input.Name, input.Sku, input.Price, input.DeveloperId, input.PublisherId);
        game.ChangeDetails(input.Description, input.ReleaseDate);
        foreach (var genre in input.GenreIds) game.AddGenre(genre);
        await unitOfWork.Games.AddAsync(game, ct);
        await unitOfWork.SaveChangesAsync(ct);
        if (cache is not null) await CacheKeys.InvalidateAsync(cache, "GameChanged");
        await PostCommit.PublishAsync(publisher, new GameCreatedEvent(game.Id, game.Name, game.Price, Convert.ToHexString(game.RowVersion)), logger);
        return mapper.Map<GameDto>(game);
    }
    private void CheckVersion(Game game, byte[] version)
    {
        if (!game.RowVersion.SequenceEqual(version)) throw new ConflictException("Stale RowVersion.");
        unitOfWork.Games.SetOriginalVersion(game, version);
    }
    public async Task<GameDto> UpdateAsync(long id, UpdateGameDto input, CancellationToken ct)
    {
        var game = await Load(id, ct, true); CheckVersion(game, input.RowVersion);
        await CheckReferences(input.DeveloperId, input.PublisherId, input.GenreIds, ct);
        var oldName = game.Name; var oldPrice = game.Price;
        game.Rename(input.Name); game.ChangePrice(input.Price); game.ChangeReferences(input.DeveloperId, input.PublisherId);
        game.ChangeDetails(input.Description, input.ReleaseDate);
        foreach (var old in game.GameGenres.Select(x => x.GenreId).Except(input.GenreIds).ToArray()) game.RemoveGenre(old);
        foreach (var genre in input.GenreIds) game.AddGenre(genre);
        await unitOfWork.SaveChangesAsync(ct);
        if (cache is not null) await CacheKeys.InvalidateAsync(cache, "GameChanged");
        var sourceVersion = Convert.ToHexString(game.RowVersion);
        if (oldName != game.Name) await PostCommit.PublishAsync(publisher, new GameRenamedEvent(game.Id, game.Name, game.Price, sourceVersion), logger);
        if (oldPrice != game.Price) await PostCommit.PublishAsync(publisher, new GamePriceChangedEvent(game.Id, game.Name, oldPrice, game.Price, sourceVersion), logger);
        return mapper.Map<GameDto>(game);
    }
    public async Task<GameDto> ChangePriceAsync(long id, ChangePriceDto input, CancellationToken ct)
    {
        var game = await Load(id, ct, true); CheckVersion(game, input.RowVersion); var oldPrice = game.Price; game.ChangePrice(input.Price);
        await unitOfWork.SaveChangesAsync(ct);
        if (cache is not null) await CacheKeys.InvalidateAsync(cache, "GameChanged");
        if (oldPrice != game.Price) await PostCommit.PublishAsync(publisher, new GamePriceChangedEvent(game.Id, game.Name, oldPrice, game.Price, Convert.ToHexString(game.RowVersion)), logger);
        return mapper.Map<GameDto>(game);
    }
    public async Task<GameDto> PublishAsync(long id,CancellationToken ct) { var game=await Load(id,ct,true); game.Publish(); await unitOfWork.SaveChangesAsync(ct); if(cache is not null) await CacheKeys.InvalidateAsync(cache,"GameChanged"); return mapper.Map<GameDto>(game); }
    public async Task DeleteAsync(long id, CancellationToken ct)
    { var game = await Load(id, ct, true); game.SoftDelete(); await unitOfWork.SaveChangesAsync(ct);
        if (cache is not null) await CacheKeys.InvalidateAsync(cache, "GameChanged");
        await PostCommit.PublishAsync(publisher, new GameDeletedEvent(game.Id, game.Name, game.Price, Convert.ToHexString(game.RowVersion)), logger); }
    public async Task<IReadOnlyList<GameDto>> RecentlyAddedAsync(long genreId, DateTime since, CancellationToken ct)
        => mapper.Map<List<GameDto>>(await unitOfWork.GameGenres.GetRecentlyAddedAsync(genreId, since, ct));
}
