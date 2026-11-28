using MediatR;
using Platform.Caching;
using Reviews.Application.Caching;
using FluentValidation;
using Reviews.Domain;
using MongoDB.Bson;
using AutoMapper;
namespace Reviews.Application;

public sealed record GetReviewsListQuery(long? GameId = null, string? Search = null, int Page = 1, int PageSize = 20) : IQuery<PagedResult<ReviewDto>>;
public sealed class GetReviewsListQueryHandler(IReviewQueries queries, TwoLevelCache? cache = null) : IRequestHandler<GetReviewsListQuery, PagedResult<ReviewDto>>
{
    public async Task<PagedResult<ReviewDto>> Handle(GetReviewsListQuery q, CancellationToken ct)
    {
        if (cache is null || q.GameId is not long id || !string.IsNullOrEmpty(q.Search)) return await queries.GetListAsync(q.GameId,q.Search,q.Page,q.PageSize,ct);
        return (await CacheKeys.ReadAsync<PagedResult<ReviewDto>>(cache,CacheKeys.Game(id,q.Page,q.PageSize), token => queries.GetListAsync(id,null,q.Page,q.PageSize,token),ct))!;
    }
}
public sealed class GetReviewsListQueryValidator : AbstractValidator<GetReviewsListQuery>
{
    public GetReviewsListQueryValidator() { RuleFor(x => x.GameId).Must(v => !v.HasValue || v > 0); RuleFor(x => x.Page).InclusiveBetween(1, 1000000); RuleFor(x => x.PageSize).InclusiveBetween(1,100); RuleFor(x => x.Search).MaximumLength(200); }
}
