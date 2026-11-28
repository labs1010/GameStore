using MediatR;
using Platform.Caching;
using Reviews.Application.Caching;
using FluentValidation;
using Reviews.Domain;
using MongoDB.Bson;
using AutoMapper;
namespace Reviews.Application;

public sealed record CreateReviewCommand(long GameId, string GameName, string AuthorId, string AuthorName, int Rating, string Text) : ICommand<ReviewDto>;
public sealed class CreateReviewCommandHandler(IReviewRepository reviews, IMapper mapper, TwoLevelCache? cache = null) : IRequestHandler<CreateReviewCommand, ReviewDto>
{
    public async Task<ReviewDto> Handle(CreateReviewCommand cmd, CancellationToken ct)
    {
        var entity = new Review(cmd.GameId, cmd.GameName, new Author(cmd.AuthorName, cmd.AuthorId, cmd.AuthorName), cmd.Rating, cmd.Text);
        await reviews.AddAsync(entity, ct); if (cache is not null) await CacheKeys.InvalidateAsync(cache,"ReviewCreated"); return mapper.Map<ReviewDto>(entity);
    }
}
public sealed class CreateReviewCommandValidator : AbstractValidator<CreateReviewCommand>
{
    public CreateReviewCommandValidator(IReviewRepository reviews)
    {
        RuleFor(x => x.GameId).GreaterThan(0); RuleFor(x => x.GameName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AuthorId).NotEmpty().MaximumLength(200); RuleFor(x => x.AuthorName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Rating).InclusiveBetween(1, 5); RuleFor(x => x.Text).NotEmpty().MaximumLength(2000);
        RuleFor(x => x).MustAsync(async (cmd, ct) => !await reviews.ExistsAsync(cmd.GameId, cmd.AuthorId, ct)).WithErrorCode("DuplicateReview").WithMessage("Author already reviewed this game.")
            .When(x => x.GameId > 0 && !string.IsNullOrWhiteSpace(x.AuthorId) && x.AuthorId.Length <= 200 && !string.IsNullOrWhiteSpace(x.AuthorName) && x.AuthorName.Length <= 100 && !string.IsNullOrWhiteSpace(x.GameName) && x.GameName.Length <= 200 && x.Rating is >= 1 and <= 5 && !string.IsNullOrWhiteSpace(x.Text) && x.Text.Length <= 2000);
    }
}
