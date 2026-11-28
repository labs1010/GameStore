using AutoMapper;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Reviews.Application;
using Reviews.Domain;
using Xunit;
namespace Reviews.Tests;
public class ApplicationTests
{
    [Fact] public async Task InvalidRatingStopsHandlerAndDatabase()
    {
        var repo = Substitute.For<IReviewRepository>();
        var behavior = new ValidationBehavior<CreateReviewCommand,ReviewDto>(new[] {new CreateReviewCommandValidator(repo)},NullLogger<ValidationBehavior<CreateReviewCommand,ReviewDto>>.Instance);
        var called = false;
        var error = await Assert.ThrowsAsync<ValidationException>(() => behavior.Handle(new(1,"Game","qa","QA",10,"Text"),() => { called = true; return Task.FromResult(new ReviewDto()); },default));
        Assert.Contains(error.Errors,x => x.PropertyName == "Rating"); Assert.False(called); Assert.Empty(repo.ReceivedCalls());
    }
    [Fact] public async Task DuplicateValidationStopsHandlerWithConflict()
    {
        var repo = Substitute.For<IReviewRepository>(); repo.ExistsAsync(1,"qa",Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));
        var behavior = new ValidationBehavior<CreateReviewCommand,ReviewDto>(new[] {new CreateReviewCommandValidator(repo)},NullLogger<ValidationBehavior<CreateReviewCommand,ReviewDto>>.Instance);
        var called = false;
        await Assert.ThrowsAsync<ConflictException>(() => behavior.Handle(new(1,"Game","qa","QA",5,"Text"),() => { called = true; return Task.FromResult(new ReviewDto()); },default)); Assert.False(called);
    }
    [Fact] public void AutoMapperMapsNestedValues()
    {
        var services = new ServiceCollection(); services.AddLogging(); services.AddApplication(new ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider(); var mapper = provider.GetRequiredService<IMapper>(); mapper.ConfigurationProvider.AssertConfigurationIsValid();
        var r = new Review(1,"Game",new Author("QA","qa","QA"),4,"Text"); r.AddComment(new Author("Other"),"Hi");
        var dto = mapper.Map<ReviewDto>(r); Assert.Equal(r.Id.ToString(),dto.Id); Assert.Equal("qa",dto.Author.UserId); Assert.Equal(1,dto.CommentsCount); Assert.Equal("Hi",dto.Comments[0].Text);
    }
    [Fact] public void DomainAndApplicationDoNotReferenceOuterLayers()
    {
        var domain = typeof(Review).Assembly.GetReferencedAssemblies().Select(x=>x.Name).ToArray();
        var app = typeof(CreateReviewCommand).Assembly.GetReferencedAssemblies().Select(x=>x.Name).ToArray();
        Assert.DoesNotContain(domain,n=>n!.StartsWith("Reviews.")); Assert.DoesNotContain("MongoDB.Driver",domain);
        Assert.DoesNotContain("Reviews.Infrastructure",app); Assert.DoesNotContain("Reviews.WebApi",app); Assert.DoesNotContain("MongoDB.Driver",app);
    }
}
