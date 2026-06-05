using IdentityService.API.Extensions;
using IdentityService.API.SignalR;
using Microsoft.OpenApi.Models;
using Shared.Infrastructure.Messaging;

#if DEBUG
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    EnvironmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? Environments.Development
});
#else
var builder = WebApplication.CreateBuilder(args);
#endif
var configuration = builder.Configuration;
var services = builder.Services;

services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://127.0.0.1:5500", "http://localhost:5500", "http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

services.AddControllers();
services.AddSignalR();

builder.AddDb();
services.AddServices();
builder.ConfigureOptions();
services.AddRabbitMQMessaging(configuration.GetSection("RabbitMQ"));

services.AddEndpointsApiExplorer();
services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Identity Service API",
        Version = "v1",
    });
});

services.AddApiAutorization(configuration);

var app = builder.Build();

app.AddMiddlewares();

app.UseCors();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "avatars");
if (!Directory.Exists(uploadsPath))
{
    Directory.CreateDirectory(uploadsPath);
}

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(
        Path.Combine(Directory.GetCurrentDirectory(), "wwwroot")),
    RequestPath = "" 
});

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Identity Service API");
    options.RoutePrefix = "";
});

app.UseEndpoints(endpoints =>
{
    endpoints.MapControllers();
    endpoints.MapHub<PresenceHub>("/hubs/presence")
        .RequireAuthorization();
    endpoints.MapHub<FriendsHub>("/hubs/friends")
        .RequireAuthorization();
});

await app.SeedDatabaseAsync();
app.Run();
