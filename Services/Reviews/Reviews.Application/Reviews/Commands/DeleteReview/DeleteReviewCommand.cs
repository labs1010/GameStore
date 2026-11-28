using MediatR;
using Platform.Caching;
using Reviews.Application.Caching;
using FluentValidation;
using Reviews.Domain;
using MongoDB.Bson;
using AutoMapper;
namespace Reviews.Application;

public sealed record DeleteReviewCommand(string Id, int ExpectedVersion) : ICommand;
public sealed class DeleteReviewCommandHandler(IReviewRepository reviews, TwoLevelCache? cache = null) : IRequestHandler<DeleteReviewCommand>
{
    public async Task Handle(DeleteReviewCommand cmd, CancellationToken ct) { await reviews.DeleteAsync(ObjectId.Parse(cmd.Id), cmd.ExpectedVersion, ct); if (cache is not null) await CacheKeys.InvalidateAsync(cache,"ReviewDeleted"); }
}
public sealed class DeleteReviewCommandValidator : AbstractValidator<DeleteReviewCommand>
{
    public DeleteReviewCommandValidator() { RuleFor(x => x.Id).Must(id => ObjectId.TryParse(id, out _)); RuleFor(x => x.ExpectedVersion).GreaterThanOrEqualTo(0); }
}
