using System.Diagnostics;

namespace ProjectService.API.Middlewares;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var correlationId = context.Items["CorrelationId"]?.ToString() ?? "unknown";
        var method = context.Request.Method;
        var path = context.Request.Path;
        var queryString = context.Request.QueryString;

        _logger.LogInformation(
            "Request started: {Method} {Path}{QueryString} [CorrelationId: {CorrelationId}]",
            method, path, queryString, correlationId);

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var statusCode = context.Response.StatusCode;

            _logger.LogInformation(
                "Request completed: {Method} {Path}{QueryString} {StatusCode} in {ElapsedMs}ms [CorrelationId: {CorrelationId}]",
                method, path, queryString, statusCode, stopwatch.ElapsedMilliseconds, correlationId);
        }
    }
}


