namespace Catalog.Domain;
public sealed class GameDetail
{
    public long GameId { get; private set; }
    public string Description { get; private set; } = "";
    public DateOnly ReleaseDate { get; private set; }
    private GameDetail() { }
    internal GameDetail(string description, DateOnly releaseDate) => Change(description, releaseDate);
    internal void Change(string description, DateOnly releaseDate)
    { if (string.IsNullOrWhiteSpace(description) || description.Length > 1000 || releaseDate == default) throw new DomainException("Invalid details."); Description = description; ReleaseDate = releaseDate; }
}
