namespace Catalog.Domain;
public sealed class Genre : AuditedEntity
{
    public string Name { get; private set; } = "";
    private readonly List<GameGenre> _gameGenres = [];
    public IReadOnlyCollection<GameGenre> GameGenres => _gameGenres.AsReadOnly();
    private Genre() { }
    public Genre(string name) => Rename(name);
    public void Rename(string name) { EnsureActive(); Name = ValidName(name); Touch(); }
}
