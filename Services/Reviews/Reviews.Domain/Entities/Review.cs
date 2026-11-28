using MongoDB.Bson;
namespace Reviews.Domain;
public sealed class Review : BaseEntity
{
    private List<Comment> _comments = new();
    public long GameId { get; private set; }
    public string GameName { get; private set; } = null!;
    public Author Author { get; private set; } = null!;
    public int Rating { get; private set; }
    public string Text { get; private set; } = null!;
    public IReadOnlyList<Comment> Comments => _comments.AsReadOnly();
    public ObjectId? DiscussionId { get; private set; }
    private string[]? _screenshots;
    public IReadOnlyList<string>? Screenshots => _screenshots is null ? null : Array.AsReadOnly(_screenshots);
    public int? PlaytimeHours { get; private set; }
    private Review() { }
    public Review(long gameId, string gameName, Author author, int rating, string text)
    {
        GameId = Guard.Game(gameId); GameName = Guard.Text(gameName, 200, nameof(gameName)); Author = Guard.Author(author);
        Rating = new ReviewRating(rating).Value; Text = new ReviewText(text).Value;
    }
    public void SetProjectedGameName(string name) => GameName = Guard.Text(name, 200, nameof(name));
    public void Edit(int rating, string text)
    {
        var checkedRating = new ReviewRating(rating); var checkedText = new ReviewText(text);
        Rating = checkedRating.Value; Text = checkedText.Value; Touch();
    }
    public void AddComment(Author author, string text)
    {
        if (_comments.Count >= 20) throw new DomainException("At most 20 comments.");
        _comments.Add(new Comment(author, text, DateTime.UtcNow)); Touch();
    }
}
public sealed class Comment
{
    public Author Author { get; }
    public string Text { get; }
    public DateTime CreatedAt { get; }
    public Comment(Author author, string text, DateTime createdAt) { Author = Guard.Author(author); Text = new ReviewText(text).Value; CreatedAt = createdAt; }
}
