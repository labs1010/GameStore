using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Platform.ServiceDefaults;
using Xunit;
namespace Platform.Tests;
public sealed class CorrelationTests
{
    [Theory]
    [InlineData(null)] [InlineData("client-123")] [InlineData("bad id")]
    public async Task MiddlewareUsesValidId(string? supplied)
    {
        var context = new DefaultHttpContext();
        if (supplied is not null) context.Request.Headers[CorrelationIdMiddleware.HeaderName] = supplied;
        var middleware = new CorrelationIdMiddleware(ctx => { Assert.NotEmpty(ctx.Request.Headers[CorrelationIdMiddleware.HeaderName].ToString()); return Task.CompletedTask; }, NullLogger<CorrelationIdMiddleware>.Instance);
        await middleware.InvokeAsync(context);
        var id = context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString();
        Assert.Equal(id,context.Request.Headers[CorrelationIdMiddleware.HeaderName].ToString());
        if (supplied == "client-123") Assert.Equal(supplied,id); else Assert.True(Guid.TryParse(id,out _));
    }
    [Fact] public async Task HandlerPropagatesId()
    {
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        accessor.HttpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = "client-123";
        using var handler = new CorrelationIdHandler(accessor) { InnerHandler = new Capture() };
        using var invoker = new HttpMessageInvoker(handler);
        using var request = new HttpRequestMessage(HttpMethod.Get,"http://test");
        using var response = await invoker.SendAsync(request,default);
        accessor.HttpContext = null;
    }
    [Fact] public async Task DefaultsRegisterDependencies()
    {
        var builder = WebApplication.CreateBuilder(); builder.AddServiceDefaults();
        await using var app = builder.Build();
        Assert.NotNull(app.Services.GetRequiredService<IHttpClientFactory>());
        Assert.NotNull(app.Services.GetRequiredService<Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckService>());
        Assert.NotNull(app.Services.GetRequiredService<CorrelationIdHandler>());
    }
    private sealed class Capture : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        { Assert.Equal("client-123",Assert.Single(request.Headers.GetValues(CorrelationIdMiddleware.HeaderName))); return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)); }
    }
}
