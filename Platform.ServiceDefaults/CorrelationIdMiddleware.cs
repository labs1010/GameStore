using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Serilog.Context;
namespace Platform.ServiceDefaults;
public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-Id";
    public async Task InvokeAsync(HttpContext context)
    {
        var supplied = context.Request.Headers[HeaderName];
        var valid = supplied.Count == 1 && supplied[0] is { Length: > 0 and <= 128 } value && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
        var id = valid ? supplied.ToString() : Guid.NewGuid().ToString();
        context.Request.Headers[HeaderName] = id;
        context.Response.Headers[HeaderName] = id;
        context.Response.OnStarting(() => { context.Response.Headers[HeaderName] = id; return Task.CompletedTask; });
        using var property = LogContext.PushProperty("CorrelationId", id);
        using var scope = logger.BeginScope(new Dictionary<string,object> { ["CorrelationId"] = id });
        Activity.Current?.SetTag("correlation.id", id);
        var sw = Stopwatch.StartNew();
        logger.LogInformation("Request started {Method} {Path}; generated={Generated}", context.Request.Method, context.Request.Path, !valid);
        try { await next(context); }
        finally { logger.LogInformation("Request finished {StatusCode} in {ElapsedMs} ms", context.Response.StatusCode, sw.Elapsed.TotalMilliseconds); }
    }
}
