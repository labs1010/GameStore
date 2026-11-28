using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Platform.Aggregator.Resilience;
using Polly;
using Xunit;
namespace Platform.Tests;
public sealed class Lab07HttpRetryTests
{
    private sealed class Stub(Func<int,HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        private int calls;
        public int Calls => calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct) => send(Interlocked.Increment(ref calls),request,ct);
    }
    [Theory,InlineData("GET",true,2),InlineData("POST",true,1),InlineData("GET",false,1)]
    public async Task RetryOnlySafeOperations(string method,bool transient,int expected)
    {
        var stub=new Stub((n,_,_)=>Task.FromResult(new HttpResponseMessage(transient && n==1?HttpStatusCode.ServiceUnavailable:HttpStatusCode.OK)));
        var services=new ServiceCollection();services.AddLogging();
        services.AddHttpClient("test").ConfigurePrimaryHttpMessageHandler(()=>stub).AddStandardResilienceHandler(o=>{
            ClientPolicy.Reviews.ConfigureHttp(o);o.Retry.UseJitter=false;o.Retry.Delay=TimeSpan.FromMilliseconds(10);o.Retry.BackoffType=DelayBackoffType.Constant;
        });
        using var provider=services.BuildServiceProvider();using var client=provider.GetRequiredService<IHttpClientFactory>().CreateClient("test");
        using var request=new HttpRequestMessage(new HttpMethod(method),"http://test.local/");using var result=await client.SendAsync(request);
        Assert.Equal(expected,stub.Calls);Assert.Equal(method=="POST"&&transient?HttpStatusCode.ServiceUnavailable:HttpStatusCode.OK,result.StatusCode);
    }
}
