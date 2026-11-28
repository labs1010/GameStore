using Ardalis.Specification;
using Ardalis.Specification.EntityFrameworkCore;
using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
namespace Catalog.Dal.Repositories;
public interface IGameRepository : IGenericRepository<Game>
{
    Task<Game?> GetWithDetailsAsync(long id, CancellationToken ct = default, bool tracking = false);
    Task<bool> ExistsBySkuAsync(string sku, CancellationToken ct = default);
    Task<IReadOnlyList<Game>> ListAsync(ISpecification<Game> spec, CancellationToken ct = default);
    Task<int> CountAsync(ISpecification<Game> spec, CancellationToken ct = default);
    void SetOriginalVersion(Game game, byte[] version);
}
public sealed class GameRepository(AppDbContext context) : GenericRepository<Game>(context), IGameRepository
{
    public Task<Game?> GetWithDetailsAsync(long id, CancellationToken ct = default, bool tracking = false)
    {
        var query = Set.Include(x => x.GameDetail).Include(x => x.Developer).Include(x => x.Publisher)
            .Include(x => x.GameGenres).ThenInclude(x => x.Genre).AsSingleQuery();
        return (tracking ? query : query.AsNoTracking()).FirstOrDefaultAsync(x => x.Id == id, ct);
    }
    public Task<bool> ExistsBySkuAsync(string sku, CancellationToken ct = default) => Set.IgnoreQueryFilters().AnyAsync(x => x.Sku == sku, ct);
    public async Task<IReadOnlyList<Game>> ListAsync(ISpecification<Game> spec, CancellationToken ct = default)
        => await Set.AsNoTracking().WithSpecification(spec).ToListAsync(ct);
    public Task<int> CountAsync(ISpecification<Game> spec, CancellationToken ct = default)
        => SpecificationEvaluator.Default.GetQuery(Set.AsNoTracking(), spec, evaluateCriteriaOnly: true).CountAsync(ct);
    public void SetOriginalVersion(Game game, byte[] version)
    {
        Context.Entry(game).Property(x => x.RowVersion).OriginalValue = version;
        Context.Entry(game).Property(x => x.UpdatedAt).IsModified = true;
    }
}
