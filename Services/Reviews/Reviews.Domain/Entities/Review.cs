using MongoDB.Bson;
namespace Reviews.Domain;
public sealed class Review : BaseEntity
{
    private List<Comment> _comments = new();
    public long GameId { get; private set; }
    public string GameName { get; private set; } = null!;
    public Author Author { get; private set; } = null!;
    private ReviewRating _rating = null!;
    public int Rating { get => _rating.Value; private set => _rating = new ReviewRating(value); }
    private ReviewText _text = null!;
    public string Text { get => _text.Value; private set => _text = new ReviewText(value); }
    public IReadOnlyList<Comment> Comments => _comments.AsReadOnly();
    public ObjectId? DiscussionId { get; private set; }
    private string[]? _screenshots;
    public IReadOnlyList<string>? Screenshots => _screenshots is null ? null : Array.AsReadOnly(_screenshots);
    public int? PlaytimeHours { get; private set; }
    private Review() { }
    public Review(long gameId, string gameName, Author author, int rating, string text)
    {
        GameId = Guard.Game(gameId); GameName = Guard.Text(gameName, 200, nameof(gameName)); Author = Guard.Author(author);
        _rating = new ReviewRating(rating); _text = new ReviewText(text);
    }
    public void SetProjectedGameName(string name) => GameName = Guard.Text(name, 200, nameof(name));
    public void Edit(int rating, string text)
    {
        var checkedRating = new ReviewRating(rating); var checkedText = new ReviewText(text);
        _rating = checkedRating; _text = checkedText; Touch();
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
    private readonly ReviewText _text;
    public string Text => _text.Value;
    public DateTime CreatedAt { get; }
    public Comment(Author author, string text, DateTime createdAt) { Author = Guard.Author(author); _text = new ReviewText(text); CreatedAt = createdAt; }
}
