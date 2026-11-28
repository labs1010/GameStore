using MongoDB.Bson;
namespace Reviews.Domain;
public sealed class Message : BaseEntity
{
    public ObjectId DiscussionId { get; private set; }
    public Author Author { get; private set; } = null!;
    private ReviewText _text = null!;
    public string Text { get => _text.Value; private set => _text = new ReviewText(value); }
    private Message() { }
    public Message(ObjectId discussionId, Author author, string text)
    { if (discussionId == ObjectId.Empty) throw new DomainException("DiscussionId required."); DiscussionId = discussionId; Author = Guard.Author(author); _text = new ReviewText(text); }
}
