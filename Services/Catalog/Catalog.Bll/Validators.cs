using FluentValidation;
namespace Catalog.Bll;
public sealed class CreateGameDtoValidator : AbstractValidator<CreateGameDto>
{
    public CreateGameDtoValidator()
    {
        RuleFor(x => x.Sku).Matches(@"\A[A-Z0-9-]+\z");
        RuleFor(x => x.Name).Must(x => !string.IsNullOrWhiteSpace(x));
        RuleFor(x => x.Description).Must(x => !string.IsNullOrWhiteSpace(x));
        RuleFor(x => x.Price).Must(x => decimal.Round(x, 2) == x);
        RuleFor(x => x.ReleaseDate).NotEqual(default(DateOnly));
        RuleFor(x => x.GenreIds).Must(x => x is not null && x.Length <= 50 && x.All(y => y > 0) && x.Distinct().Count() == x.Length).WithMessage("Use up to 50 distinct positive genre IDs.");
    }
}
public sealed class UpdateGameDtoValidator : AbstractValidator<UpdateGameDto>
{
    public UpdateGameDtoValidator()
    {
        RuleFor(x => x.Name).Must(x => !string.IsNullOrWhiteSpace(x));
        RuleFor(x => x.Description).Must(x => !string.IsNullOrWhiteSpace(x));
        RuleFor(x => x.Price).Must(x => decimal.Round(x, 2) == x);
        RuleFor(x => x.ReleaseDate).NotEqual(default(DateOnly));
        RuleFor(x => x.GenreIds).Must(x => x is not null && x.Length <= 50 && x.All(y => y > 0) && x.Distinct().Count() == x.Length);
    }
}
public sealed class ChangePriceDtoValidator : AbstractValidator<ChangePriceDto>
{
    public ChangePriceDtoValidator() => RuleFor(x => x.Price).Must(x => decimal.Round(x, 2) == x);
}
public sealed class GameQueryValidator : AbstractValidator<GameQuery>
{
    public GameQueryValidator()
    {
        RuleFor(x => x.MinPrice).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.MaxPrice).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.MaxPrice).Must((q, max) => !max.HasValue || !q.MinPrice.HasValue || max.Value >= q.MinPrice.Value).WithMessage("MaxPrice must be at least MinPrice.");
        RuleFor(x => x.GenreId).GreaterThan(0L);
        RuleFor(x => x.DeveloperId).GreaterThan(0L);
        RuleFor(x => x.PublisherId).GreaterThan(0L);
        RuleFor(x => x.SortBy).Must(x => x is "name" or "price");
        RuleFor(x => x.SortDir).Must(x => x is "asc" or "desc");
    }
}
