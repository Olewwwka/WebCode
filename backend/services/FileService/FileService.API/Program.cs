using FileService.API.Extensions;
using FileService.API.Middlewares;
using FileService.Application.EventHandlers;
using FileService.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts.Events;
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

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://127.0.0.1:5500", "http://localhost:5500", "http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "File Service API",
        Version = "v1",
        Description = "API for managing project files"
    });

    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddFileServiceDbContext(builder.Configuration, builder.Environment);
builder.Services.AddFileServices(builder.Configuration);
builder.Services.AddMinIO(builder.Configuration);
builder.Services.AddRabbitMQMessaging(builder.Configuration.GetSection("RabbitMQ"));
builder.Services.AddFileServiceAuthorization(builder.Configuration);

builder.Services.AddEventConsumer(QueueConfigurations.FileServiceProjectEvents);

var app = builder.Build();

var scopeFactory = app.Services.GetRequiredService<IServiceScopeFactory>();
var registry = app.Services.GetRequiredService<IEventConsumerRegistry>();
registry.RegisterHandler<ProjectCreatedEvent>(
    EventTypes.ProjectCreated,
    async (envelope, ct) =>
    {
        using var scope = scopeFactory.CreateScope();
        await ProjectCreatedEventHandler.Handle(envelope, scope.ServiceProvider, ct);
    });

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<FileServiceDbContext>();
        context.Database.Migrate();
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while migrating the database.");
    }
}

app.UseMiddleware<GlobalExceptionHandler>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "File Service API v1");
        options.RoutePrefix = "";
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

