using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Savanna.ServiceDefaults.Extensions;

public sealed class ServiceExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ServiceExceptionHandler> _logger;

    /// Summary:
    /// Receives the service logger used for unexpected failures.
    public ServiceExceptionHandler(ILogger<ServiceExceptionHandler> logger) => _logger = logger;

    /// Summary:
    /// Logs the original cause and returns a safe problem response.
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Request failed: {TraceId}", context.TraceIdentifier);
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError, Title = "The request could not be completed.",
            Extensions = { ["traceId"] = context.TraceIdentifier }
        }, cancellationToken);
        return true;
    }
}
