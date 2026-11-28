using Ardalis.Specification;
using Catalog.Domain;
namespace Catalog.Bll.Specifications;
public sealed class GamesByGenreSpec : Specification<Game>
{
    public GamesByGenreSpec(long genreId, int page, int pageSize)
    {
        Query.Where(x => x.GameGenres.Any(g => g.GenreId == genreId && !g.Genre.IsDeleted));
        Query.Include(x => x.GameGenres).ThenInclude(x => x.Genre);
        Query.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize);
    }
}
