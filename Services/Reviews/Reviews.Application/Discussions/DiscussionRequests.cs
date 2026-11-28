using MediatR;
using FluentValidation;
using Reviews.Domain;
using MongoDB.Bson;
using AutoMapper;
namespace Reviews.Application;

public sealed record CreateDiscussionCommand(long GameId, string GameName, string Title, string AuthorId, string AuthorName) : ICommand<DiscussionDto>;
public sealed class CreateDiscussionCommandHandler(IDiscussionRepository repo, IMapper mapper) : IRequestHandler<CreateDiscussionCommand, DiscussionDto>
{
    public async Task<DiscussionDto> Handle(CreateDiscussionCommand cmd, CancellationToken ct) {  var entity = new Discussion(cmd.GameId, cmd.GameName, cmd.Title, new Author(cmd.AuthorName, cmd.AuthorId, cmd.AuthorName)); await repo.AddAsync(entity, ct); return mapper.Map<DiscussionDto>(entity); }
}
public sealed class CreateDiscussionCommandValidator : AbstractValidator<CreateDiscussionCommand>
{ public CreateDiscussionCommandValidator() { RuleFor(x => x.GameId).GreaterThan(0); RuleFor(x => x.GameName).NotEmpty().MaximumLength(200); RuleFor(x => x.Title).NotEmpty().MaximumLength(200); RuleFor(x => x.AuthorId).NotEmpty().MaximumLength(200); RuleFor(x => x.AuthorName).NotEmpty().MaximumLength(100); } }
public sealed record GetDiscussionByIdQuery(string Id) : IQuery<DiscussionDto>;
public sealed class GetDiscussionByIdQueryHandler(IDiscussionRepository repo, IMapper mapper) : IRequestHandler<GetDiscussionByIdQuery, DiscussionDto>
{ public async Task<DiscussionDto> Handle(GetDiscussionByIdQuery q, CancellationToken ct) => mapper.Map<DiscussionDto>(await repo.GetByIdAsync(ObjectId.Parse(q.Id), ct) ?? throw new NotFoundException("Discussion not found.")); }
public sealed class GetDiscussionByIdQueryValidator : AbstractValidator<GetDiscussionByIdQuery> { public GetDiscussionByIdQueryValidator() => RuleFor(x => x.Id).Must(id => ObjectId.TryParse(id, out _)); }
