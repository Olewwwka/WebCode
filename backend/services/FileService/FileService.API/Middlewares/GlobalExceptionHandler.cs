using FileService.Core.Exceptions;
using System.Net;
using System.Text.Json;

namespace FileService.API.Middlewares;

public class GlobalExceptionHandler
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(RequestDelegate next, ILogger<GlobalExceptionHandler> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var code = HttpStatusCode.InternalServerError;
        var message = "An error occurred while processing your request.";

        switch (exception)
        {
            case Core.Exceptions.FileNotFoundException:
                code = HttpStatusCode.NotFound;
                message = exception.Message;
                break;
            case FileAccessDeniedException:
                code = HttpStatusCode.Forbidden;
                message = exception.Message;
                break;
            case InvalidFileOperationException:
                code = HttpStatusCode.BadRequest;
                message = exception.Message;
                break;
            case FileUploadFailedException:
                code = HttpStatusCode.InternalServerError;
                message = exception.Message;
                break;
        }

        var result = JsonSerializer.Serialize(new { error = message });
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)code;
        return context.Response.WriteAsync(result);
    }
}


