using MediatR;
using FluentValidation;
using Reviews.Domain;
using MongoDB.Bson;
using AutoMapper;
namespace Reviews.Application;

public sealed record CreateMessageCommand(string DiscussionId, string Text, string AuthorId, string AuthorName) : ICommand<MessageDto>;
public sealed class CreateMessageCommandHandler(IMessageRepository repo, IMapper mapper, IDiscussionRepository discussions) : IRequestHandler<CreateMessageCommand, MessageDto>
{
    public async Task<MessageDto> Handle(CreateMessageCommand cmd, CancellationToken ct) { if (await discussions.GetByIdAsync(ObjectId.Parse(cmd.DiscussionId), ct) is null) throw new NotFoundException("Discussion not found."); var entity = new Message(ObjectId.Parse(cmd.DiscussionId), new Author(cmd.AuthorName, cmd.AuthorId, cmd.AuthorName), cmd.Text); await repo.AddAsync(entity, ct); return mapper.Map<MessageDto>(entity); }
}
public sealed class CreateMessageCommandValidator : AbstractValidator<CreateMessageCommand>
{ public CreateMessageCommandValidator() { RuleFor(x => x.DiscussionId).Must(id => ObjectId.TryParse(id, out _)); RuleFor(x => x.Text).NotEmpty().MaximumLength(2000); RuleFor(x => x.AuthorId).NotEmpty().MaximumLength(200); RuleFor(x => x.AuthorName).NotEmpty().MaximumLength(100); } }
public sealed record GetMessageByIdQuery(string Id) : IQuery<MessageDto>;
public sealed class GetMessageByIdQueryHandler(IMessageRepository repo, IMapper mapper) : IRequestHandler<GetMessageByIdQuery, MessageDto>
{ public async Task<MessageDto> Handle(GetMessageByIdQuery q, CancellationToken ct) => mapper.Map<MessageDto>(await repo.GetByIdAsync(ObjectId.Parse(q.Id), ct) ?? throw new NotFoundException("Message not found.")); }
public sealed class GetMessageByIdQueryValidator : AbstractValidator<GetMessageByIdQuery> { public GetMessageByIdQueryValidator() => RuleFor(x => x.Id).Must(id => ObjectId.TryParse(id, out _)); }
