using System.ComponentModel.DataAnnotations;
namespace Catalog.Bll;
public sealed record GameDto(long Id, string Name, string Sku, decimal Price, long DeveloperId, long PublisherId, byte[] RowVersion) { public bool IsPublished { get; init; } = true; }
public sealed record ReferenceDto(long Id, string Name);
public sealed record GameDetailsDto(long Id, string Name, string Sku, decimal Price, long DeveloperId, long PublisherId, byte[] RowVersion, string DeveloperName, string PublisherName, string? Description, DateOnly? ReleaseDate, IReadOnlyList<ReferenceDto> Genres);
public sealed record GenreWithGamesDto(long Id, string Name, IReadOnlyList<GameDto> Games);
public sealed class CreateGameDto
{
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [Required, StringLength(50)] public string Sku { get; init; } = "";
    [Range(typeof(decimal), "0.01", "9999999999.99")] public decimal Price { get; init; }
    [Range(typeof(long), "1", "9223372036854775807")] public long DeveloperId { get; init; }
    [Range(typeof(long), "1", "9223372036854775807")] public long PublisherId { get; init; }
    [Required, StringLength(1000)] public string Description { get; init; } = "";
    public DateOnly ReleaseDate { get; init; }
    [Required] public long[] GenreIds { get; init; } = [];
}
public sealed class UpdateGameDto
{
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [Range(typeof(decimal), "0.01", "9999999999.99")] public decimal Price { get; init; }
    [Range(typeof(long), "1", "9223372036854775807")] public long DeveloperId { get; init; }
    [Range(typeof(long), "1", "9223372036854775807")] public long PublisherId { get; init; }
    [Required, StringLength(1000)] public string Description { get; init; } = "";
    public DateOnly ReleaseDate { get; init; }
    [Required] public long[] GenreIds { get; init; } = [];
    [Required, MinLength(8), MaxLength(8)] public byte[] RowVersion { get; init; } = [];
}
public sealed class ChangePriceDto
{
    [Range(typeof(decimal), "0.01", "9999999999.99")] public decimal Price { get; init; }
    [Required, MinLength(8), MaxLength(8)] public byte[] RowVersion { get; init; } = [];
}
public sealed class GameQuery
{
    [Range(1, 20000000)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 20;
    [StringLength(150)] public string? Search { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public long? GenreId { get; init; }
    public long? DeveloperId { get; init; }
    public long? PublisherId { get; init; }
    public string SortBy { get; init; } = "name";
    public string SortDir { get; init; } = "asc";
}
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNext => Page < TotalPages;
    public bool HasPrevious => Page > 1;
}
