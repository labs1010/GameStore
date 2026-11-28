using Platform.Security;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Platform.ServiceDefaults;
using Yarp.ReverseProxy.Forwarder;
using Yarp.ReverseProxy.Model;
var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddPlatformSecurity("gateway");
builder.Services.AddHttpClient("gateway-readiness",c=>c.Timeout=TimeSpan.FromSeconds(2));
builder.Services.AddHealthChecks().AddCheck<DownstreamReadiness>("downstream",tags:new[]{"ready"},timeout:TimeSpan.FromSeconds(12));
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy")).AddServiceDiscoveryDestinationResolver();
var app = builder.Build();
app.UsePlatformSecurity();
app.UseMiddleware<CorrelationIdMiddleware>();
app.MapReverseProxy(proxy =>
{
    proxy.Use(async (context, next) =>
    {
        var sw = Stopwatch.StartNew();
        var feature = context.GetReverseProxyFeature();
        var route = feature.Route.Config.RouteId;
        var cluster = feature.Cluster.Config.ClusterId;
        try { await next(); }
        finally
        {
            var error = context.Features.Get<IForwarderErrorFeature>();
            var status = context.Response.StatusCode;
            var tags = new TagList { { "route", route }, { "status", status } };
            GatewayMetrics.Requests.Add(1, tags);
            GatewayMetrics.Duration.Record(sw.Elapsed.TotalMilliseconds, tags);
            if (status >= 500 || error is not null) GatewayMetrics.Errors.Add(1, tags);
            app.Logger.LogInformation("{Method} {Path} -> {Route} {Cluster}: {StatusCode} in {ElapsedMs} ms; {ResponseBytes} bytes; IP {ClientIp}", context.Request.Method, context.Request.Path, route, cluster, status, sw.Elapsed.TotalMilliseconds, context.Response.ContentLength, context.Connection.RemoteIpAddress?.ToString());
            if (error is not null) app.Logger.LogWarning("Proxy failure {Route} {Error} {ErrorType}", route, error.Error, error.Exception?.GetType().Name);
        }
    });
    proxy.UseSessionAffinity(); proxy.UseLoadBalancing(); proxy.UsePassiveHealthChecks();
});
app.MapDefaultEndpoints();
app.Run();
static class GatewayMetrics
{
    private static readonly Meter Meter = new("GameStore.Gateway");
    public static readonly Counter<long> Requests = Meter.CreateCounter<long>("gateway.requests");
    public static readonly Counter<long> Errors = Meter.CreateCounter<long>("gateway.errors");
    public static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("gateway.duration", "ms");
}
