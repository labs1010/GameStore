using System.Diagnostics;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Reviews.Domain;
namespace Reviews.Application;
public sealed class ValidationBehavior<TRequest,TResponse>(IEnumerable<IValidator<TRequest>> validators, ILogger<ValidationBehavior<TRequest,TResponse>> logger) : IPipelineBehavior<TRequest,TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var results = await Task.WhenAll(validators.Select(v => v.ValidateAsync(new ValidationContext<TRequest>(request), ct)));
        var failures = results.SelectMany(r => r.Errors).ToList();
        if (failures.Count != 0)
        {
            logger.LogInformation("Validation rejected {Request}; handler not invoked; errors={Count}", typeof(TRequest).Name, failures.Count);
            if (failures.All(f => f.ErrorCode == "DuplicateReview")) throw new ConflictException("Author already reviewed this game.");
            throw new ValidationException(failures);
        }
        return await next();
    }
}
public sealed class LoggingBehavior<TRequest,TResponse>(ILogger<LoggingBehavior<TRequest,TResponse>> logger) : IPipelineBehavior<TRequest,TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    { logger.LogInformation("Request {Request}", typeof(TRequest).Name); var result = await next(); logger.LogInformation("Completed {Request}; response={ResponseType}; reviewId={ReviewId}; itemCount={ItemCount}", typeof(TRequest).Name, typeof(TResponse).Name, result is ReviewDto dto ? dto.Id : null, result is PagedResult<ReviewDto> page ? page.Items.Count : (int?)null); return result; }
}
public sealed class PerformanceBehavior<TRequest,TResponse>(ILogger<PerformanceBehavior<TRequest,TResponse>> logger) : IPipelineBehavior<TRequest,TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    { var sw = Stopwatch.StartNew(); logger.LogInformation("Invoking handler {Request}", typeof(TRequest).Name); try { return await next(); } finally { if (sw.ElapsedMilliseconds > 500) logger.LogWarning("Slow request {Request}: {Elapsed} ms", typeof(TRequest).Name, sw.ElapsedMilliseconds); } }
}
public sealed class ExceptionHandlingBehavior<TRequest,TResponse>(ILogger<ExceptionHandlingBehavior<TRequest,TResponse>> logger) : IPipelineBehavior<TRequest,TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    { try { return await next(); } catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogDebug("Pipeline failed {Request}: {ExceptionType}", typeof(TRequest).Name, ex.GetType().Name); throw; } }
}
