using Catalog.Domain;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Catalog.Api;
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception ex, CancellationToken ct)
    {
        var status = ex switch { EntityNotFoundException => 404, ValidationException => 400, ConflictException or DomainException or DbUpdateConcurrencyException => 409, _ => 500 };
        // ASP.NET Core ExceptionHandlerMiddleware also emits diagnostics; its log category is disabled in appsettings.
        if (status == 500) logger.LogError("Unhandled {ExceptionType} for {RequestPath}", ex.GetType().Name, context.Request.Path);
        else logger.LogWarning("Request {RequestPath} rejected with {StatusCode}: {ExceptionType}", context.Request.Path, status, ex.GetType().Name);
        ProblemDetails problem = ex is ValidationException validation
            ? new ValidationProblemDetails(validation.Errors.GroupBy(x => x.PropertyName).ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage).ToArray()))
            : new ProblemDetails { Detail = status == 500 ? "An unexpected error occurred." : ex is DbUpdateConcurrencyException ? "Stale RowVersion." : ex.Message };
        problem.Status = status; problem.Title = Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status);
        problem.Instance = context.Request.Path; problem.Extensions["traceId"] = context.TraceIdentifier;
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, problem.GetType(), options: null, contentType: "application/problem+json", cancellationToken: ct);
        return true;
    }
}
