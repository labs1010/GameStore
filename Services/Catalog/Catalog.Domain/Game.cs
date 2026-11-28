using System.Text.RegularExpressions;
namespace Catalog.Domain;
public sealed class Game : AuditedEntity
{
    public bool IsPublished { get; private set; } = true;
    public void Publish() { EnsureActive(); IsPublished=true; Touch(); }
    public string Name { get; private set; } = "";
    public string Sku { get; private set; } = "";
    public decimal Price { get; private set; }
    public long DeveloperId { get; private set; }
    public long PublisherId { get; private set; }
    public Developer Developer { get; private set; } = null!;
    public Publisher Publisher { get; private set; } = null!;
    public GameDetail? GameDetail { get; private set; }
    private readonly List<GameGenre> _gameGenres = [];
    public IReadOnlyCollection<GameGenre> GameGenres => _gameGenres.AsReadOnly();
    private Game() { }
    public Game(string name, string sku, decimal price, long developerId, long publisherId)
    {
        if (string.IsNullOrEmpty(sku) || !Regex.IsMatch(sku, @"\A[A-Z0-9-]{1,50}\z")) throw new DomainException("Invalid SKU.");
        IsPublished=false; Sku = sku; Rename(name); ChangePrice(price); ChangeReferences(developerId, publisherId);
    }
    public void Rename(string name) { EnsureActive(); Name = ValidName(name); Touch(); }
    public void ChangePrice(decimal price)
    {
        EnsureActive();
        if (price <= 0 || price > 9999999999.99m || decimal.Round(price, 2) != price) throw new DomainException("Price must be positive, have at most two decimal places and fit the Orders price limit.");
        Price = price; Touch();
    }
    public void ChangeReferences(long developerId, long publisherId)
    { EnsureActive(); if (developerId <= 0 || publisherId <= 0) throw new DomainException("Invalid reference."); DeveloperId = developerId; PublisherId = publisherId; Touch(); }
    public void ChangeDetails(string description, DateOnly releaseDate)
    { EnsureActive(); if (GameDetail is null) GameDetail = new GameDetail(description, releaseDate); else GameDetail.Change(description, releaseDate); Touch(); }
    public void AddGenre(long genreId)
    { EnsureActive(); if (genreId <= 0) throw new DomainException("Invalid genre."); if (_gameGenres.All(x => x.GenreId != genreId)) { _gameGenres.Add(new GameGenre(genreId)); Touch(); } }
    public void RemoveGenre(long genreId)
    { EnsureActive(); if (_gameGenres.RemoveAll(x => x.GenreId == genreId) > 0) Touch(); }
}
