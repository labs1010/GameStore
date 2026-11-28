using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
namespace Catalog.Dal.Repositories;
public interface IGameGenreRepository : IGenericRepository<GameGenre>
{
    Task<IReadOnlyList<Game>> GetRecentlyAddedAsync(long genreId, DateTime since, CancellationToken ct = default);
}
public sealed class GameGenreRepository(AppDbContext context) : GenericRepository<GameGenre>(context), IGameGenreRepository
{
    public async Task<IReadOnlyList<Game>> GetRecentlyAddedAsync(long genreId, DateTime since, CancellationToken ct = default)
        => await Set.Where(x => x.GenreId == genreId && x.AddedAt >= since && !x.Genre.IsDeleted)
            .OrderByDescending(x => x.AddedAt).ThenBy(x => x.GameId).Select(x => x.Game).AsNoTracking().ToListAsync(ct);
}
