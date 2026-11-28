using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
namespace Catalog.Dal.Repositories;
public interface IUnitOfWork
{
    IGameRepository Games { get; }
    IGenreRepository Genres { get; }
    IGameGenreRepository GameGenres { get; }
    IGenericRepository<Developer> Developers { get; }
    IGenericRepository<Publisher> Publishers { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
public sealed class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    public IGameRepository Games { get; } = new GameRepository(context);
    public IGenreRepository Genres { get; } = new GenreRepository(context);
    public IGameGenreRepository GameGenres { get; } = new GameGenreRepository(context);
    public IGenericRepository<Developer> Developers { get; } = new GenericRepository<Developer>(context);
    public IGenericRepository<Publisher> Publishers { get; } = new GenericRepository<Publisher>(context);
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try { return await context.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new ConflictException("The resource was changed by another request."); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && sql.Errors.Cast<SqlError>().Any(e => (e.Number is 2601 or 2627) && e.Message.Contains("IX_Games_Sku", StringComparison.OrdinalIgnoreCase)))
        { throw new ConflictException("SKU already exists."); }
    }
}
