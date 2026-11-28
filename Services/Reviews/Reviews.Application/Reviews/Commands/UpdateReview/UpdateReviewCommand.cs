using MediatR;
using Platform.Caching;
using Reviews.Application.Caching;
using FluentValidation;
using Reviews.Domain;
using MongoDB.Bson;
using AutoMapper;
namespace Reviews.Application;

public sealed record UpdateReviewCommand(string Id, int Rating, string Text, int ExpectedVersion) : ICommand;
public sealed class UpdateReviewCommandHandler(IReviewRepository reviews, TwoLevelCache? cache = null) : IRequestHandler<UpdateReviewCommand>
{
    public async Task Handle(UpdateReviewCommand cmd, CancellationToken ct)
    {
        var entity = await reviews.GetByIdAsync(ObjectId.Parse(cmd.Id), ct) ?? throw new NotFoundException("Review not found.");
        if (entity.Version != cmd.ExpectedVersion) throw new ConflictException("Review version changed.");
        entity.Edit(cmd.Rating, cmd.Text); await reviews.UpdateAsync(entity, cmd.ExpectedVersion, ct); if (cache is not null) await CacheKeys.InvalidateAsync(cache,"ReviewUpdated");
    }
}
public sealed class UpdateReviewCommandValidator : AbstractValidator<UpdateReviewCommand>
{
    public UpdateReviewCommandValidator() { RuleFor(x => x.Id).Must(id => ObjectId.TryParse(id, out _)); RuleFor(x => x.Rating).InclusiveBetween(1,5); RuleFor(x => x.Text).NotEmpty().MaximumLength(2000); RuleFor(x => x.ExpectedVersion).InclusiveBetween(0,int.MaxValue-1); }
}
