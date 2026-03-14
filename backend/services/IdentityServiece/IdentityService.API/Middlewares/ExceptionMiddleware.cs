using AutoMapper;
using IdentityService.Core.Exceptions;
using System.Text.Json;

namespace IdentityService.API.Middlewares
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;

        public ExceptionMiddleware(RequestDelegate next)
        {
            _next = next;
        }
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (UserNotFoundException ex)
            {
                await HandleErrorAsync(context, StatusCodes.Status404NotFound, ex.Message);
            }
            catch (UserAlreadyExistsException ex)
            {
                await HandleErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
            }
            catch (RequestAlreadyExistsException ex)
            {
                await HandleErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
            }
            catch (InvalidCredentialsException ex)
            {
                await HandleErrorAsync(context, StatusCodes.Status400BadRequest, ex.Message);
            }
            catch (UserBannedException ex)
            {
                await HandleErrorAsync(context, StatusCodes.Status403Forbidden, ex.Message);
            }
            catch (NotFoundException ex)
            {
                await HandleErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
            }
            catch(Exception ex)
            {
                await HandleErrorAsync(context, StatusCodes.Status500InternalServerError, ex.Message);
            }

        }

        private static async Task HandleErrorAsync(HttpContext context, int statusCode, string message)
        {
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";

            var response = JsonSerializer.Serialize(message);

            await context.Response.WriteAsync(response);
        }
    }
}
