using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Orders.Domain;

namespace Orders.Api;

public sealed class DomainExceptionHandler(ILogger<DomainExceptionHandler> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        int status = ex switch
        {
            NotFoundException => 404, BusinessConflictException => 409, ValidationException => 400, _ => 500
        };
        if (status == 500) log.LogError("Failure {Type} in request {RequestId}", ex.GetType().Name, http.TraceIdentifier);
        http.Response.StatusCode = status;
        await http.Response.WriteAsJsonAsync(new ProblemDetails {
            Status = status, Title = ex is DomainException ? ex.Message : "Внутрішня помилка сервера.",
            Extensions = { ["traceId"] = http.TraceIdentifier }
        }, options: null, contentType: "application/problem+json", cancellationToken: ct);
        return true;
    }
}
