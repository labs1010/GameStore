using AutoMapper;
using Platform.Caching;
using Catalog.Bll.Caching;
using Catalog.Dal.Repositories;
using Catalog.Domain;
namespace Catalog.Bll;
public interface IGenreService
{
    Task<IReadOnlyList<ReferenceDto>> GenresAsync(CancellationToken ct);
    Task<IReadOnlyList<ReferenceDto>> DevelopersAsync(CancellationToken ct);
    Task<IReadOnlyList<ReferenceDto>> PublishersAsync(CancellationToken ct);
    Task<GenreWithGamesDto> WithGamesAsync(long id, CancellationToken ct);
}
public sealed class GenreService(IUnitOfWork unitOfWork, IMapper mapper, TwoLevelCache? cache = null) : IGenreService
{
    public async Task<IReadOnlyList<ReferenceDto>> GenresAsync(CancellationToken ct) => cache is null ? await ReadGenres(ct) : (await CacheKeys.ReadAsync<List<ReferenceDto>>(cache, CacheKeys.Genres, ReadGenres, ct))!;
    private async Task<List<ReferenceDto>> ReadGenres(CancellationToken ct) => mapper.Map<List<ReferenceDto>>((await unitOfWork.Genres.GetAllAsync(ct)).Where(x => !x.IsDeleted).OrderBy(x => x.Id));
    public async Task<IReadOnlyList<ReferenceDto>> DevelopersAsync(CancellationToken ct) => mapper.Map<List<ReferenceDto>>((await unitOfWork.Developers.GetAllAsync(ct)).Where(x => !x.IsDeleted).OrderBy(x => x.Id));
    public async Task<IReadOnlyList<ReferenceDto>> PublishersAsync(CancellationToken ct) => mapper.Map<List<ReferenceDto>>((await unitOfWork.Publishers.GetAllAsync(ct)).Where(x => !x.IsDeleted).OrderBy(x => x.Id));
    public async Task<GenreWithGamesDto> WithGamesAsync(long id, CancellationToken ct) => mapper.Map<GenreWithGamesDto>(await unitOfWork.Genres.GetWithGamesAsync(id, ct) ?? throw new EntityNotFoundException("Genre not found."));
}
