namespace Reviews.Domain;
public sealed class Discussion : BaseEntity
{
    public long GameId { get; private set; }
    public string GameName { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public Author Author { get; private set; } = null!;
    public void SetProjectedGameName(string name) => GameName = Guard.Text(name, 200, nameof(name));
    private Discussion() { }
    public Discussion(long gameId, string gameName, string title, Author author)
    { GameId = Guard.Game(gameId); GameName = Guard.Text(gameName, 200, nameof(gameName)); Title = Guard.Text(title, 200, nameof(title)); Author = Guard.Author(author); }
}
