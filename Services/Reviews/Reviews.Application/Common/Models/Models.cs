using MediatR;
namespace Reviews.Application;
public interface ICommand : IRequest { }
public interface ICommand<TResponse> : IRequest<TResponse> { }
public interface IQuery<TResponse> : IRequest<TResponse> { }
public sealed record PagedResult<T>(IReadOnlyList<T> Items, long Total, int Page, int PageSize);
public sealed class AuthorDto { public string UserId { get; set; } = ""; public string DisplayName { get; set; } = ""; public string Alias { get; set; } = ""; }
public sealed class CommentDto { public AuthorDto Author { get; set; } = new(); public string Text { get; set; } = ""; public DateTime CreatedAt { get; set; } }
public sealed class ReviewDto
{
    public string Id { get; set; } = "";
    public long GameId { get; set; }
    public string GameName { get; set; } = "";
    public AuthorDto Author { get; set; } = new();
    public int Rating { get; set; }
    public string Text { get; set; } = "";
    public List<CommentDto> Comments { get; set; } = new();
    public int CommentsCount { get; set; }
    public string? DiscussionId { get; set; }
    public List<string>? Screenshots { get; set; }
    public int? PlaytimeHours { get; set; }
    public int Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
public sealed class DiscussionDto { public string Id { get; set; } = ""; public long GameId { get; set; } public string GameName { get; set; } = ""; public string Title { get; set; } = ""; public AuthorDto Author { get; set; } = new(); }
public sealed class MessageDto { public string Id { get; set; } = ""; public string DiscussionId { get; set; } = ""; public AuthorDto Author { get; set; } = new(); public string Text { get; set; } = ""; }
