using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Mockarium.Api.Middleware;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger, IProblemDetailsService problems)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            KeyNotFoundException => (404, "Not found", "The requested workspace, studio or resource does not exist."),
            ArgumentException => (400, "Invalid request", "Check required values, types, dates, working hours and relationship targets."),
            InvalidOperationException => (409, "Conflict", "The operation conflicts with existing configuration, records or relationships."),
            _ => (0, "", "")
        };
        if (status == 0) return false;
        logger.LogWarning(exception, "Application API request failed with status {Status}", status);
        context.Response.StatusCode = status;
        await problems.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = status, Title = title, Detail = detail, Instance = context.Request.Path
            }
        });
        return true;
    }
}
