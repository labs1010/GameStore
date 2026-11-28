using MediatR;
using FluentValidation;
using Reviews.Domain;
using MongoDB.Bson;
using AutoMapper;
namespace Reviews.Application;

public sealed record DeleteReviewCommand(string Id, int ExpectedVersion) : ICommand;
public sealed class DeleteReviewCommandHandler(IReviewRepository reviews) : IRequestHandler<DeleteReviewCommand>
{
    public Task Handle(DeleteReviewCommand cmd, CancellationToken ct) => reviews.DeleteAsync(ObjectId.Parse(cmd.Id), cmd.ExpectedVersion, ct);
}
public sealed class DeleteReviewCommandValidator : AbstractValidator<DeleteReviewCommand>
{
    public DeleteReviewCommandValidator() { RuleFor(x => x.Id).Must(id => ObjectId.TryParse(id, out _)); RuleFor(x => x.ExpectedVersion).GreaterThanOrEqualTo(0); }
}
