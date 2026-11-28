namespace Catalog.Domain;
public sealed class GameGenre
{
    public long GameId { get; private set; }
    public long GenreId { get; private set; }
    public DateTime AddedAt { get; private set; } = DateTime.UtcNow;
    public Game Game { get; private set; } = null!;
    public Genre Genre { get; private set; } = null!;
    private GameGenre() { }
    internal GameGenre(long genreId) => GenreId = genreId;
}
