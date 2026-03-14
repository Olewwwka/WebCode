using System.Net;
using System.Text.Json;
using FluentValidation;
using ProjectService.API.Contracts;
using ProjectService.Core.Exceptions;

namespace ProjectService.API.Middlewares;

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
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var response = context.Response;
        response.ContentType = "application/json";

        var errorResponse = exception switch
        {
            ProjectNotFoundException ex => new ErrorResponse
            {
                Error = "ProjectNotFound",
                Code = "PROJECT_NOT_FOUND",
                Message = ex.Message,
                Details = null
            },
            ProjectAccessDeniedException ex => new ErrorResponse
            {
                Error = "ProjectAccessDenied",
                Code = "PROJECT_ACCESS_DENIED",
                Message = ex.Message,
                Details = null
            },
            ProjectMemberNotFoundException ex => new ErrorResponse
            {
                Error = "ProjectMemberNotFound",
                Code = "PROJECT_MEMBER_NOT_FOUND",
                Message = ex.Message,
                Details = null
            },
            InvalidProjectOperationException ex => new ErrorResponse
            {
                Error = "InvalidProjectOperation",
                Code = "INVALID_PROJECT_OPERATION",
                Message = ex.Message,
                Details = null
            },
            ProjectInviteExpiredException ex => new ErrorResponse
            {
                Error = "ProjectInviteExpired",
                Code = "PROJECT_INVITE_EXPIRED",
                Message = ex.Message,
                Details = null
            },
            ValidationException ex => new ErrorResponse
            {
                Error = "ValidationError",
                Code = "VALIDATION_ERROR",
                Message = "One or more validation errors occurred",
                Details = ex.Errors.GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())
            },
            _ => new ErrorResponse
            {
                Error = "InternalServerError",
                Code = "INTERNAL_SERVER_ERROR",
                Message = "An unexpected error occurred",
                Details = null
            }
        };

        response.StatusCode = exception switch
        {
            ProjectNotFoundException => (int)HttpStatusCode.NotFound,
            ProjectAccessDeniedException => (int)HttpStatusCode.Forbidden,
            ProjectMemberNotFoundException => (int)HttpStatusCode.NotFound,
            InvalidProjectOperationException => (int)HttpStatusCode.BadRequest,
            ProjectInviteExpiredException => (int)HttpStatusCode.BadRequest,
            ValidationException => (int)HttpStatusCode.UnprocessableEntity,
            _ => (int)HttpStatusCode.InternalServerError
        };

        if (response.StatusCode == (int)HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "An unhandled exception occurred");
        }

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var json = JsonSerializer.Serialize(errorResponse, jsonOptions);
        await response.WriteAsync(json);
    }
}


