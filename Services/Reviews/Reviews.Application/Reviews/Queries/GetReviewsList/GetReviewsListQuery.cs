using MediatR;
using FluentValidation;
using Reviews.Domain;
using MongoDB.Bson;
using AutoMapper;
namespace Reviews.Application;

public sealed record GetReviewsListQuery(long? GameId = null, string? Search = null, int Page = 1, int PageSize = 20) : IQuery<PagedResult<ReviewDto>>;
public sealed class GetReviewsListQueryHandler(IReviewQueries queries) : IRequestHandler<GetReviewsListQuery, PagedResult<ReviewDto>>
{
    public Task<PagedResult<ReviewDto>> Handle(GetReviewsListQuery q, CancellationToken ct) => queries.GetListAsync(q.GameId, q.Search, q.Page, q.PageSize, ct);
}
public sealed class GetReviewsListQueryValidator : AbstractValidator<GetReviewsListQuery>
{
    public GetReviewsListQueryValidator() { RuleFor(x => x.GameId).Must(v => !v.HasValue || v > 0); RuleFor(x => x.Page).InclusiveBetween(1, 1000000); RuleFor(x => x.PageSize).InclusiveBetween(1,100); RuleFor(x => x.Search).MaximumLength(200); }
}
