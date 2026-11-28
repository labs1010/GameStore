using MediatR;
using FluentValidation;
using Reviews.Domain;
using MongoDB.Bson;
using AutoMapper;
namespace Reviews.Application;

public sealed record GetReviewByIdQuery(string Id) : IQuery<ReviewDto>;
public sealed class GetReviewByIdQueryHandler(IReviewQueries queries) : IRequestHandler<GetReviewByIdQuery, ReviewDto>
{
    public async Task<ReviewDto> Handle(GetReviewByIdQuery q, CancellationToken ct) => await queries.GetByIdAsync(q.Id, ct) ?? throw new NotFoundException("Review not found.");
}
public sealed class GetReviewByIdQueryValidator : AbstractValidator<GetReviewByIdQuery> { public GetReviewByIdQueryValidator() => RuleFor(x => x.Id).Must(id => ObjectId.TryParse(id, out _)); }
