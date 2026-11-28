using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
namespace Catalog.Dal.Repositories;
public interface IGenreRepository : IGenericRepository<Genre>
{
    Task<Genre?> GetWithGamesAsync(long id, CancellationToken ct = default);
}
public sealed class GenreRepository(AppDbContext context) : GenericRepository<Genre>(context), IGenreRepository
{
    public async Task<Genre?> GetWithGamesAsync(long id, CancellationToken ct = default)
    {
        var genre = await Set.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, ct);
        if (genre is null) return null;
        await Context.Entry(genre).Collection(x => x.GameGenres).Query().Include(x => x.Game).LoadAsync(ct);
        return genre;
    }
}
