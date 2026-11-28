using Catalog.Bll;
using Catalog.Domain;
using GameStore.Grpc.Catalog;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;
namespace Catalog.Tests;
public sealed class GrpcTests
{
    [Fact] public async Task RpcStatusAndBigint()
    {
        var service=Substitute.For<IGameService>();var id=long.MaxValue;
        service.GetAsync(id,Arg.Any<CancellationToken>()).Returns(new GameDto(id,"Game","G",9999999999.99m,1,1,new byte[8]));
        service.GetAsync(99,Arg.Any<CancellationToken>()).ThrowsAsync(new EntityNotFoundException("missing"));
        using var factory=new WebApplicationFactory<Program>().WithWebHostBuilder(b=>b.ConfigureServices(s=>s.AddScoped(_=>service)));
        using var channel=GrpcChannel.ForAddress("http://localhost",new GrpcChannelOptions{HttpHandler=factory.Server.CreateHandler()});
        var method=new Method<GetGameRequest,GameReply>(MethodType.Unary,"gamestore.catalog.v1.CatalogService","GetGame",
            Marshallers.Create<GetGameRequest>(x=>x.ToByteArray(),bytes=>GetGameRequest.Parser.ParseFrom(bytes)),
            Marshallers.Create<GameReply>(x=>x.ToByteArray(),bytes=>GameReply.Parser.ParseFrom(bytes)));
        async Task<GameReply> Get(long key) {using var call=channel.CreateCallInvoker().AsyncUnaryCall(method,null,new CallOptions(headers:new Metadata{{"x-correlation-id","lab06-test"}},deadline:DateTime.UtcNow.AddSeconds(5)),new GetGameRequest{Id=key});var result=await call.ResponseAsync;var headers=await call.ResponseHeadersAsync;Assert.Contains(headers,x=>x.Key=="x-correlation-id" && x.Value=="lab06-test");return result;}
        Assert.Equal(StatusCode.InvalidArgument,(await Assert.ThrowsAsync<RpcException>(()=>Get(0))).StatusCode);
        Assert.Equal(StatusCode.NotFound,(await Assert.ThrowsAsync<RpcException>(()=>Get(99))).StatusCode);
        var result=await Get(id);Assert.Equal(id,result.Id);Assert.Equal("9999999999.99",result.Price);
    }
}
