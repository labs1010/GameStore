using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Reviews.Domain;
namespace Reviews.WebApi;
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        var status = ex switch {
            NotFoundException => 404, ValidationException => 400, DomainException => 400, ConflictException => 409,
            MongoWriteException { WriteError.Category: ServerErrorCategory.DuplicateKey } => 409,
            MongoWriteException => 400, MongoConnectionException => 503, TimeoutException => 503, MongoException => 500, _ => 500
        };
        // Log classification, not driver exception messages, credentials or review bodies.
        logger.Log(status >= 500 ? LogLevel.Error : LogLevel.Information, "HTTP failure {Status} {ExceptionType} {RequestId}", status, ex.GetType().Name, http.TraceIdentifier);
        ProblemDetails problem = ex is ValidationException validation ? new ValidationProblemDetails(validation.Errors.GroupBy(x => x.PropertyName).ToDictionary(g => string.IsNullOrEmpty(g.Key) ? "request" : g.Key, g => g.Select(x => x.ErrorMessage).Distinct().ToArray())) : new ProblemDetails();
        problem.Status = status;
        problem.Title = status switch { 400 => "Invalid request", 404 => "Not found", 409 => "Conflict", 503 => "Database unavailable", _ => "Internal server error" };
        problem.Detail = ex is DomainException or NotFoundException or ConflictException ? ex.Message : null;
        problem.Extensions["traceId"] = http.TraceIdentifier;
        http.Response.StatusCode = status;
        if (problem is ValidationProblemDetails validationProblem)
            await http.Response.WriteAsJsonAsync(validationProblem, options: null, contentType: "application/problem+json", cancellationToken: ct);
        else await http.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken: ct);
        return true;
    }
}
