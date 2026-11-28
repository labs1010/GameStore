using AutoMapper;
using Reviews.Domain;
namespace Reviews.Application;
public sealed class ReviewProfile : Profile
{
    public ReviewProfile()
    {
        CreateMap<Author, AuthorDto>(); CreateMap<Comment, CommentDto>();
        CreateMap<Review, ReviewDto>().ForMember(d => d.Id, o => o.MapFrom(s => s.Id.ToString())).ForMember(d => d.CommentsCount, o => o.MapFrom(s => s.Comments.Count))
            .ForMember(d => d.DiscussionId, o => o.MapFrom(s => s.DiscussionId.HasValue ? s.DiscussionId.Value.ToString() : null))
            .ForMember(d => d.Screenshots, o => { o.AllowNull(); o.MapFrom(s => s.Screenshots); });
        CreateMap<Discussion, DiscussionDto>().ForMember(d => d.Id, o => o.MapFrom(s => s.Id.ToString()));
        CreateMap<Message, MessageDto>().ForMember(d => d.Id, o => o.MapFrom(s => s.Id.ToString())).ForMember(d => d.DiscussionId, o => o.MapFrom(s => s.DiscussionId.ToString()));
    }
}
