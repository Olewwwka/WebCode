using IdentityService.API.Middlewares;

namespace IdentityService.API.Extensions
{
    public static class MiddlewaresExtension
    {
        public static void AddMiddlewares(this IApplicationBuilder app)
        {
            app.UseMiddleware<ExceptionMiddleware>();
        }
    }
}
