using Ardalis.Specification;
using Catalog.Domain;
namespace Catalog.Bll.Specifications;
public sealed class GamesFilterSpec : Specification<Game>
{
    public GamesFilterSpec(GameQuery q)
    {
        Query.Include(x => x.GameGenres).ThenInclude(x => x.Genre);
        if (!string.IsNullOrWhiteSpace(q.Search)) Query.Where(x => x.Name.Contains(q.Search));
        if (q.MinPrice.HasValue) Query.Where(x => x.Price >= q.MinPrice.Value);
        if (q.MaxPrice.HasValue) Query.Where(x => x.Price <= q.MaxPrice.Value);
        if (q.DeveloperId.HasValue) Query.Where(x => x.DeveloperId == q.DeveloperId.Value);
        if (q.PublisherId.HasValue) Query.Where(x => x.PublisherId == q.PublisherId.Value);
        if (q.GenreId.HasValue) Query.Where(x => x.GameGenres.Any(g => g.GenreId == q.GenreId.Value && !g.Genre.IsDeleted));
        if (q.SortBy == "price" && q.SortDir == "desc") Query.OrderByDescending(x => x.Price).ThenBy(x => x.Id);
        else if (q.SortBy == "price") Query.OrderBy(x => x.Price).ThenBy(x => x.Id);
        else if (q.SortDir == "desc") Query.OrderByDescending(x => x.Name).ThenBy(x => x.Id);
        else Query.OrderBy(x => x.Name).ThenBy(x => x.Id);
        Query.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize);
    }
}
