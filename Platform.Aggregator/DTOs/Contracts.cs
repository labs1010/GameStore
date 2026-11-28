using System.Text.Json;
namespace Platform.Aggregator.DTOs;
public sealed record OrderItemDto(long OrderId, long GameId, string GameName, decimal UnitPrice, int Quantity);
public sealed record OrderDto(long Id, long CustomerId, DateTime OrderDate, string Status, byte[] RowVersion, JsonElement? Details, IReadOnlyList<OrderItemDto> Items, IReadOnlyList<JsonElement> History);
public sealed record GameDto(long Id, string Name, string Sku, decimal Price, long DeveloperId, long PublisherId, byte[] RowVersion);
public sealed record AuthorDto(string UserId, string DisplayName, string Alias);
public sealed record ReviewDto(string Id, long GameId, string GameName, AuthorDto Author, int Rating, string Text, IReadOnlyList<JsonElement> Comments, int CommentsCount, string? DiscussionId, IReadOnlyList<string>? Screenshots, int? PlaytimeHours, int Version, DateTime CreatedAt, DateTime? UpdatedAt);
public sealed record ReviewPage(IReadOnlyList<ReviewDto> Items, long Total, int Page, int PageSize);
public sealed record FullOrderDto(OrderDto Order, IReadOnlyList<GameDto> Games, IReadOnlyList<ReviewDto> Reviews, IReadOnlyList<string> Warnings);
