using System.Net.Http.Json;
using System.Text.Json;
using Catalog.Bll;
using Catalog.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;
namespace Catalog.Tests;
public class ApiTests : IDisposable
{
    private readonly IGameService games=Substitute.For<IGameService>();
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;
    private static GameDto Sample => new(7,"Test","TEST-1",10,1,1,new byte[8]);
    private static CreateGameDto Input => new() { Name="Test",Sku="TEST-1",Price=10,DeveloperId=1,PublisherId=1,Description="Demo",ReleaseDate=new DateOnly(2025,1,1),GenreIds=[1] };
    public ApiTests()
    {
        factory=new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.ConfigureServices(s => s.AddScoped(_ => games)));
        client=factory.CreateClient();
    }
    public void Dispose() { client.Dispose(); factory.Dispose(); }
    [Fact] public async Task CreatedLocationAndGet()
    {
        games.CreateAsync(Arg.Any<CreateGameDto>(),Arg.Any<CancellationToken>()).Returns(Sample);
        games.GetAsync(7,Arg.Any<CancellationToken>()).Returns(Sample);
        var response=await client.PostAsJsonAsync("/api/games",Input);
        Assert.Equal(201,(int)response.StatusCode); Assert.EndsWith("/api/games/7",response.Headers.Location!.ToString());
        Assert.Equal("TEST-1",(await response.Content.ReadFromJsonAsync<GameDto>())!.Sku);
        Assert.Equal(7L,(await client.GetFromJsonAsync<GameDto>("/api/games/7"))!.Id);
    }
    [Fact] public async Task PagingResponse()
    {
        games.ListAsync(Arg.Any<GameQuery>(),Arg.Any<CancellationToken>()).Returns(new PagedResult<GameDto>([Sample],6,2,5));
        var result=await client.GetFromJsonAsync<PagedResult<GameDto>>("/api/games?page=2&pageSize=5");
        Assert.Equal(6,result!.TotalCount); Assert.Equal(2,result.TotalPages); Assert.False(result.HasNext); Assert.True(result.HasPrevious);
    }
    [Theory,InlineData("/api/games?page=0"),InlineData("/api/games?pageSize=101"),InlineData("/api/games?minPrice=20&maxPrice=10"),InlineData("/api/games?sortBy=nope")]
    public async Task InvalidQuery(string url) => await Problem(await client.GetAsync(url),400,true);
    [Fact] public async Task InvalidNameAndPrice()
        => await Problem(await client.PostAsJsonAsync("/api/games",new { name="",sku="TEST-1",price=0,developerId=1,publisherId=1,description="Demo",releaseDate="2025-01-01",genreIds=new[]{1} }),400,true);
    [Fact] public async Task InvalidSku()
        => await Problem(await client.PostAsJsonAsync("/api/games",new { name="Test",sku="bad sku",price=1,developerId=1,publisherId=1,description="Demo",releaseDate="2025-01-01",genreIds=new[]{1} }),400,true);
    [Fact] public async Task Missing()
    { games.GetAsync(99,Arg.Any<CancellationToken>()).ThrowsAsync(new EntityNotFoundException("Missing")); await Problem(await client.GetAsync("/api/games/99"),404); }
    [Fact] public async Task Duplicate()
    { games.CreateAsync(Arg.Any<CreateGameDto>(),Arg.Any<CancellationToken>()).ThrowsAsync(new ConflictException("Duplicate")); await Problem(await client.PostAsJsonAsync("/api/games",Input),409); }
    [Fact] public async Task StaleVersion()
    { games.ChangePriceAsync(7,Arg.Any<ChangePriceDto>(),Arg.Any<CancellationToken>()).ThrowsAsync(new ConflictException("Stale")); await Problem(await client.PatchAsJsonAsync("/api/games/7/price",new ChangePriceDto { Price=12,RowVersion=new byte[8] }),409); }
    [Fact] public async Task UpdateAndDelete()
    {
        games.UpdateAsync(7,Arg.Any<UpdateGameDto>(),Arg.Any<CancellationToken>()).Returns(Sample);
        var result=await client.PutAsJsonAsync("/api/games/7",new UpdateGameDto { Name="Test",Price=10,DeveloperId=1,PublisherId=1,Description="Demo",ReleaseDate=new DateOnly(2025,1,1),RowVersion=new byte[8] });
        Assert.Equal(200,(int)result.StatusCode); Assert.Equal("TEST-1",(await result.Content.ReadFromJsonAsync<GameDto>())!.Sku);
        Assert.Equal(204,(int)(await client.DeleteAsync("/api/games/7")).StatusCode);
    }
    [Fact] public async Task SwaggerContainsBothSpecs()
    { var json=await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json"); Assert.True(json.GetProperty("paths").TryGetProperty("/api/games/by-genre/{id}",out _)); }
    private static async Task Problem(HttpResponseMessage response,int status,bool fields=false)
    { Assert.Equal(status,(int)response.StatusCode); Assert.Equal("application/problem+json",response.Content.Headers.ContentType!.MediaType); var json=await response.Content.ReadFromJsonAsync<JsonElement>(); Assert.Equal(status,json.GetProperty("status").GetInt32()); if(fields) Assert.NotEmpty(json.GetProperty("errors").EnumerateObject()); }
}
