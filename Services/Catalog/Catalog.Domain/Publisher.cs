namespace Catalog.Domain;
public sealed class Publisher : AuditedEntity
{
    public string Name { get; private set; } = "";
    private readonly List<Game> _games = [];
    public IReadOnlyCollection<Game> Games => _games.AsReadOnly();
    private Publisher() { }
    public Publisher(string name) => Rename(name);
    public void Rename(string name) { EnsureActive(); Name = ValidName(name); Touch(); }
}
