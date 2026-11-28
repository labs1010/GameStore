namespace Reviews.Application;
public interface IReviewQueries
{
    Task<ReviewDto?> GetByIdAsync(string id, CancellationToken ct);
    Task<PagedResult<ReviewDto>> GetListAsync(long? gameId, string? search, int page, int pageSize, CancellationToken ct);
}
