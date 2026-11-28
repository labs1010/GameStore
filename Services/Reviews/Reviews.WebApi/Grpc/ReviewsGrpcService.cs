using Platform.Security;
using System.Globalization;
using Grpc.Core;
using GameStore.Grpc.Reviews;
using MediatR;
using Reviews.Application;
namespace Reviews.WebApi.Grpc;
[RequirePermission("reviews:read")]
public sealed class ReviewsGrpcService(ISender sender) : ReviewsService.ReviewsServiceBase
{
    public override async Task<ReviewsReply> GetForGames(GetForGamesRequest request,ServerCallContext context)
    {
        if(request.GameIds.Count==0 || request.GameIds.Count>100 || request.GameIds.Any(id=>id<=0) || request.Page is <1 or >1000000 || request.PageSize is <1 or >100)
            throw new RpcException(new Status(StatusCode.InvalidArgument,"Invalid ids or pagination"));
        var reply=new ReviewsReply();
        try
        {
            foreach(var id in request.GameIds.Distinct())
            {
                var result=await sender.Send(new GetReviewsListQuery(id,null,request.Page,request.PageSize),context.CancellationToken);
                var page=new ReviewPage { GameId=id,Total=result.Total,Page=result.Page,PageSize=result.PageSize };
                page.Items.AddRange(result.Items.Select(ToReply)); reply.Pages.Add(page);
            }
            return reply;
        }
        catch(FluentValidation.ValidationException) { throw new RpcException(new Status(StatusCode.InvalidArgument,"Invalid review query")); }
        catch(Reviews.Domain.NotFoundException) { throw new RpcException(new Status(StatusCode.NotFound,"Review not found")); }
        catch(Reviews.Domain.ConflictException) { throw new RpcException(new Status(StatusCode.FailedPrecondition,"Review conflict")); }
        catch(MongoDB.Driver.MongoException) { throw new RpcException(new Status(StatusCode.Unavailable,"Reviews database unavailable")); }
        catch(TimeoutException) { throw new RpcException(new Status(StatusCode.Unavailable,"Reviews database timeout")); }
    }
    private static Author ToAuthor(AuthorDto a)=>new() { UserId=a.UserId,DisplayName=a.DisplayName,Alias=a.Alias };
    public static Review ToReply(ReviewDto dto)
    {
        var r=new Review { Id=dto.Id,GameId=dto.GameId,GameName=dto.GameName,Author=ToAuthor(dto.Author),Rating=dto.Rating,Text=dto.Text,CommentsCount=dto.CommentsCount,Version=dto.Version,CreatedAt=dto.CreatedAt.ToString("O",CultureInfo.InvariantCulture),HasScreenshotsList=dto.Screenshots is not null };
        r.Comments.AddRange(dto.Comments.Select(c=>new Comment { Author=ToAuthor(c.Author),Text=c.Text,CreatedAt=c.CreatedAt.ToString("O",CultureInfo.InvariantCulture) }));
        if(dto.Screenshots is not null) r.Screenshots.AddRange(dto.Screenshots);
        if(dto.DiscussionId is not null) r.DiscussionId=dto.DiscussionId;
        if(dto.PlaytimeHours.HasValue) r.PlaytimeHours=dto.PlaytimeHours.Value;
        if(dto.UpdatedAt.HasValue) r.UpdatedAt=dto.UpdatedAt.Value.ToString("O",CultureInfo.InvariantCulture);
        return r;
    }
}
