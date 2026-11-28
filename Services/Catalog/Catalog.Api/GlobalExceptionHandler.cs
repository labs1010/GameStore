using Catalog.Domain;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Catalog.Api;
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception ex, CancellationToken ct)
    {
        var status = ex switch { EntityNotFoundException => 404, ValidationException => 400, ConflictException or DomainException or DbUpdateConcurrencyException => 409, _ => 500 };
        // ExceptionHandlerMiddleware logging is suppressed by ServiceDefaults; emit a single safe record.
        logger.Log(status == 500 ? LogLevel.Error : LogLevel.Warning,
            "Request rejected: {StatusCode}, {ExceptionType}, {TraceId}", status, ex.GetType().Name, context.TraceIdentifier);
        // Exception messages, attempted values, SQL and credentials must never leave the server.
        ProblemDetails problem = ex is ValidationException validation
            ? new ValidationProblemDetails(validation.Errors.GroupBy(x => x.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(_ => "Invalid value.").Distinct().ToArray()))
            : new ProblemDetails { Detail = status switch {
                404 => "The requested resource was not found.",
                409 when ex is DbUpdateConcurrencyException => "Stale RowVersion.",
                409 => "The request conflicts with the current resource state.",
                _ => "An unexpected error occurred." } };
        problem.Status = status;
        problem.Title = Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status);
        problem.Extensions["traceId"] = context.TraceIdentifier;
        if (environment.IsDevelopment())
        {
            problem.Extensions["exceptionType"] = ex.GetType().FullName;
            // Stack frame method names only: no file paths, exception messages or argument values.
            problem.Extensions["diagnosticFrames"] = (new System.Diagnostics.StackTrace(ex, false).GetFrames() ?? Array.Empty<System.Diagnostics.StackFrame>())
                .Take(12).Select(frame => frame.GetMethod()?.DeclaringType?.FullName + "." + frame.GetMethod()?.Name).ToArray();
        }
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, problem.GetType(), options: null, contentType: "application/problem+json", cancellationToken: ct);
        return true;
    }
}
